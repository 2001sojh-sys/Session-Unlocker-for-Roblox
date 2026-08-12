using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SessionUnlockerForRoblox
{
    internal sealed class HandleCloseResult
    {
        internal bool Success { get; set; }
        internal int ScannedHandleCount { get; set; }
        internal int EventHandleCount { get; set; }
        internal int MatchingHandleCount { get; set; }
        internal int ClosedHandleCount { get; set; }
        internal string ErrorMessage { get; set; }
        internal List<string> LogLines { get; } = new List<string>();
    }

    internal static class RobloxHandleService
    {
        private const int SystemExtendedHandleInformation = 64;
        private const int ObjectNameInformation = 1;
        private const int ObjectTypeInformation = 2;

        private const uint PROCESS_DUP_HANDLE = 0x0040;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint DUPLICATE_CLOSE_SOURCE = 0x00000001;
        private const uint DUPLICATE_SAME_ACCESS = 0x00000002;

        private const int STATUS_INFO_LENGTH_MISMATCH = unchecked((int)0xC0000004);
        private const int STATUS_BUFFER_OVERFLOW = unchecked((int)0x80000005);
        private const int STATUS_BUFFER_TOO_SMALL = unchecked((int)0xC0000023);

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX
        {
            public IntPtr Object;
            public UIntPtr UniqueProcessId;
            public UIntPtr HandleValue;
            public uint GrantedAccess;
            public ushort CreatorBackTraceIndex;
            public ushort ObjectTypeIndex;
            public uint HandleAttributes;
            public uint Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct UNICODE_STRING
        {
            public ushort Length;
            public ushort MaximumLength;
            public IntPtr Buffer;
        }

        [DllImport("ntdll.dll")]
        private static extern int NtQuerySystemInformation(
            int SystemInformationClass,
            IntPtr SystemInformation,
            int SystemInformationLength,
            out int ReturnLength);

        [DllImport("ntdll.dll")]
        private static extern int NtQueryObject(
            IntPtr Handle,
            int ObjectInformationClass,
            IntPtr ObjectInformation,
            int ObjectInformationLength,
            out int ReturnLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DuplicateHandle(
            IntPtr hSourceProcessHandle,
            IntPtr hSourceHandle,
            IntPtr hTargetProcessHandle,
            out IntPtr lpTargetHandle,
            uint dwDesiredAccess,
            [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle,
            uint dwOptions);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        internal static HandleCloseResult CloseSingletonEvent(uint processId, string singletonName)
        {
            HandleCloseResult result = new HandleCloseResult();
            IntPtr processHandle = IntPtr.Zero;
            IntPtr tableBuffer = IntPtr.Zero;

            try
            {
                result.LogLines.Add("대상 PID " + processId + "의 핸들 테이블을 읽습니다.");

                processHandle = OpenProcess(PROCESS_DUP_HANDLE | PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
                if (processHandle == IntPtr.Zero)
                {
                    int error = Marshal.GetLastWin32Error();
                    throw new Win32Exception(error, "대상 Roblox 프로세스를 열 수 없습니다. 관리자 권한으로 실행해보세요.");
                }

                int tableLength;
                tableBuffer = QuerySystemHandleTable(out tableLength);
                if (tableBuffer == IntPtr.Zero)
                    throw new InvalidOperationException("Windows 시스템 핸들 목록을 가져오지 못했습니다.");

                ulong handleCount = ReadUIntPtr(tableBuffer);
                int headerSize = IntPtr.Size * 2;
                int entrySize = Marshal.SizeOf(typeof(SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX));
                ushort? eventTypeIndex = null;

                result.LogLines.Add("시스템 핸들 스냅샷: " + handleCount.ToString("N0") + "개");

                for (ulong i = 0; i < handleCount; i++)
                {
                    long rawOffset = (long)headerSize + ((long)i * entrySize);
                    if (rawOffset < 0 || rawOffset > int.MaxValue - entrySize)
                        break;

                    IntPtr entryPtr = IntPtr.Add(tableBuffer, (int)rawOffset);
                    SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX entry =
                        (SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX)Marshal.PtrToStructure(entryPtr, typeof(SYSTEM_HANDLE_TABLE_ENTRY_INFO_EX));

                    if (entry.UniqueProcessId.ToUInt64() != processId)
                        continue;

                    result.ScannedHandleCount++;

                    if (eventTypeIndex.HasValue && entry.ObjectTypeIndex != eventTypeIndex.Value)
                        continue;

                    IntPtr sourceHandleValue = UIntPtrToIntPtr(entry.HandleValue);
                    IntPtr duplicatedHandle;

                    if (!DuplicateHandle(
                        processHandle,
                        sourceHandleValue,
                        GetCurrentProcess(),
                        out duplicatedHandle,
                        0,
                        false,
                        DUPLICATE_SAME_ACCESS))
                    {
                        continue;
                    }

                    string objectType = null;
                    string objectName = null;

                    try
                    {
                        if (!eventTypeIndex.HasValue)
                        {
                            objectType = QueryObjectString(duplicatedHandle, ObjectTypeInformation);
                            if (!string.Equals(objectType, "Event", StringComparison.OrdinalIgnoreCase))
                                continue;

                            eventTypeIndex = entry.ObjectTypeIndex;
                            result.LogLines.Add("Event 객체 형식 인덱스 확인: " + eventTypeIndex.Value);
                        }

                        result.EventHandleCount++;
                        objectName = QueryObjectString(duplicatedHandle, ObjectNameInformation);
                    }
                    finally
                    {
                        CloseHandle(duplicatedHandle);
                    }

                    if (string.IsNullOrEmpty(objectName))
                        continue;

                    bool nameMatches = objectName.IndexOf(singletonName, StringComparison.OrdinalIgnoreCase) >= 0;

                    if (!nameMatches &&
                        (objectName.IndexOf("ROBLOX", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         objectName.IndexOf("singleton", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        result.LogLines.Add(
                            "진단 후보 Event: Handle=0x" + entry.HandleValue.ToUInt64().ToString("X") +
                            ", Name=" + objectName);
                    }

                    if (!nameMatches)
                        continue;

                    result.MatchingHandleCount++;
                    result.LogLines.Add(
                        "대상 발견: Handle=0x" + entry.HandleValue.ToUInt64().ToString("X") +
                        ", Name=" + objectName);

                    IntPtr closedDuplicate;
                    bool closed = DuplicateHandle(
                        processHandle,
                        sourceHandleValue,
                        GetCurrentProcess(),
                        out closedDuplicate,
                        0,
                        false,
                        DUPLICATE_CLOSE_SOURCE | DUPLICATE_SAME_ACCESS);

                    if (closed)
                    {
                        result.ClosedHandleCount++;
                        if (closedDuplicate != IntPtr.Zero)
                            CloseHandle(closedDuplicate);

                        result.LogLines.Add("ROBLOX_singletonEvent 원본 핸들을 닫았습니다.");
                    }
                    else
                    {
                        int error = Marshal.GetLastWin32Error();
                        result.LogLines.Add("대상 핸들 닫기 실패. Win32 오류=" + error);
                    }
                }

                result.Success = result.ClosedHandleCount > 0;

                if (result.MatchingHandleCount == 0)
                {
                    result.ErrorMessage =
                        "선택한 프로세스에서 ROBLOX_singletonEvent를 찾지 못했습니다. " +
                        "이미 닫혔거나 Roblox의 현재 구현이 달라졌을 수 있습니다.";
                }
                else if (result.ClosedHandleCount == 0)
                {
                    result.ErrorMessage =
                        "ROBLOX_singletonEvent는 찾았지만 닫지 못했습니다. 관리자 권한 또는 프로세스 보호 상태를 확인하세요.";
                }

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.LogLines.Add("오류: " + ex.Message);
                return result;
            }
            finally
            {
                if (tableBuffer != IntPtr.Zero)
                    Marshal.FreeHGlobal(tableBuffer);

                if (processHandle != IntPtr.Zero)
                    CloseHandle(processHandle);
            }
        }

        private static IntPtr QuerySystemHandleTable(out int allocatedLength)
        {
            allocatedLength = 1024 * 1024;

            for (int attempt = 0; attempt < 8; attempt++)
            {
                IntPtr buffer = Marshal.AllocHGlobal(allocatedLength);
                int returnLength;
                int status = NtQuerySystemInformation(
                    SystemExtendedHandleInformation,
                    buffer,
                    allocatedLength,
                    out returnLength);

                if (status >= 0)
                    return buffer;

                Marshal.FreeHGlobal(buffer);

                if (status != STATUS_INFO_LENGTH_MISMATCH &&
                    status != STATUS_BUFFER_TOO_SMALL &&
                    status != STATUS_BUFFER_OVERFLOW)
                {
                    return IntPtr.Zero;
                }

                if (returnLength > allocatedLength)
                    allocatedLength = checked(returnLength + 65536);
                else
                    allocatedLength = checked(allocatedLength * 2);
            }

            return IntPtr.Zero;
        }

        private static string QueryObjectString(IntPtr handle, int informationClass)
        {
            int length = 1024;

            for (int attempt = 0; attempt < 4; attempt++)
            {
                IntPtr buffer = Marshal.AllocHGlobal(length);
                try
                {
                    int returnLength;
                    int status = NtQueryObject(handle, informationClass, buffer, length, out returnLength);

                    if (status >= 0)
                    {
                        UNICODE_STRING unicode =
                            (UNICODE_STRING)Marshal.PtrToStructure(buffer, typeof(UNICODE_STRING));

                        if (unicode.Length == 0 || unicode.Buffer == IntPtr.Zero)
                            return string.Empty;

                        return Marshal.PtrToStringUni(unicode.Buffer, unicode.Length / 2) ?? string.Empty;
                    }

                    if (status != STATUS_INFO_LENGTH_MISMATCH &&
                        status != STATUS_BUFFER_TOO_SMALL &&
                        status != STATUS_BUFFER_OVERFLOW)
                    {
                        return string.Empty;
                    }

                    length = returnLength > length ? returnLength + 256 : length * 2;
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }

            return string.Empty;
        }

        private static ulong ReadUIntPtr(IntPtr address)
        {
            if (IntPtr.Size == 8)
                return unchecked((ulong)Marshal.ReadInt64(address));

            return unchecked((uint)Marshal.ReadInt32(address));
        }

        private static IntPtr UIntPtrToIntPtr(UIntPtr value)
        {
            if (IntPtr.Size == 8)
                return new IntPtr(unchecked((long)value.ToUInt64()));

            return new IntPtr(unchecked((int)value.ToUInt32()));
        }
    }
}

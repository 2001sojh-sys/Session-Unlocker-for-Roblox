using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace SessionUnlockerForRoblox
{
    internal sealed class RobloxLaunchResult
    {
        public bool Success { get; set; }
        public int StartedProcessId { get; set; }
        public int DetectedRobloxProcessId { get; set; }
        public List<string> LogLines { get; } = new List<string>();
        public string ErrorMessage { get; set; }
    }

    internal static class RobloxLaunchService
    {
        private static readonly string[] RelatedProcessNames =
        {
            "RobloxPlayerBeta",
            "RobloxPlayerLauncher",
            "RobloxPlayerInstaller"
        };

        public static RobloxLaunchResult LaunchFirstAndObserve(
            string executablePath,
            string arguments,
            int observationMilliseconds)
        {
            return LaunchAndObserveInternal(executablePath, arguments, 0, observationMilliseconds, false);
        }

        public static RobloxLaunchResult LaunchSecondAndObserve(
            string executablePath,
            string arguments,
            int firstRobloxPid,
            int observationMilliseconds)
        {
            return LaunchAndObserveInternal(executablePath, arguments, firstRobloxPid, observationMilliseconds, true);
        }

        // 기존 호출명과의 호환성을 유지한다.
        public static RobloxLaunchResult LaunchAndObserve(
            string executablePath,
            string arguments,
            int firstRobloxPid,
            int observationMilliseconds)
        {
            return LaunchSecondAndObserve(executablePath, arguments, firstRobloxPid, observationMilliseconds);
        }

        private static RobloxLaunchResult LaunchAndObserveInternal(
            string executablePath,
            string arguments,
            int firstRobloxPid,
            int observationMilliseconds,
            bool requireNewPid)
        {
            RobloxLaunchResult result = new RobloxLaunchResult();

            if (!RobloxExecutableLocator.IsValid(executablePath))
            {
                result.ErrorMessage = "선택된 RobloxPlayerBeta.exe 경로가 올바르지 않습니다.";
                return result;
            }

            HashSet<int> baselineRoblox = new HashSet<int>(GetProcessIds("RobloxPlayerBeta"));
            Dictionary<string, HashSet<int>> baselineRelated = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in RelatedProcessNames)
                baselineRelated[name] = new HashSet<int>(GetProcessIds(name));

            result.LogLines.Add("직접 실행 경로: " + executablePath);
            result.LogLines.Add("실행 인수: " + (string.IsNullOrWhiteSpace(arguments) ? "(없음)" : arguments));
            result.LogLines.Add("실행 전 RobloxPlayerBeta PID: " + FormatIds(baselineRoblox));

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = executablePath,
                    Arguments = arguments ?? string.Empty,
                    WorkingDirectory = Path.GetDirectoryName(executablePath),
                    UseShellExecute = false
                };

                Process started = Process.Start(startInfo);
                if (started != null)
                {
                    result.StartedProcessId = started.Id;
                    result.LogLines.Add("CreateProcess 반환 PID: " + started.Id);
                    started.Dispose();
                }
                else
                {
                    result.LogLines.Add("Process.Start가 PID를 반환하지 않았습니다.");
                }
            }
            catch (Exception ex)
            {
                result.ErrorMessage = "RobloxPlayerBeta.exe 직접 실행 실패: " + ex.Message;
                result.LogLines.Add(result.ErrorMessage);
                return result;
            }

            Stopwatch stopwatch = Stopwatch.StartNew();
            HashSet<string> observedEvents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int candidatePid = 0;
            DateTime candidateFirstSeen = DateTime.MinValue;

            while (stopwatch.ElapsedMilliseconds < observationMilliseconds)
            {
                foreach (string processName in RelatedProcessNames)
                {
                    foreach (int pid in GetProcessIds(processName))
                    {
                        if (baselineRelated[processName].Contains(pid))
                            continue;

                        string eventKey = processName + ":" + pid;
                        if (observedEvents.Add(eventKey))
                            result.LogLines.Add("새 프로세스 감지: " + processName + ".exe PID=" + pid);

                        if (!processName.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase))
                            continue;

                        bool isCandidate = requireNewPid
                            ? pid != firstRobloxPid && !baselineRoblox.Contains(pid)
                            : !baselineRoblox.Contains(pid);

                        if (!isCandidate)
                            continue;

                        if (candidatePid == 0)
                        {
                            candidatePid = pid;
                            candidateFirstSeen = DateTime.UtcNow;
                        }
                        else if (candidatePid == pid && (DateTime.UtcNow - candidateFirstSeen).TotalMilliseconds >= 1200)
                        {
                            if (IsProcessAlive(pid))
                            {
                                result.Success = true;
                                result.DetectedRobloxProcessId = pid;
                                result.LogLines.Add((requireNewPid ? "두 번째" : "첫 번째") + " RobloxPlayerBeta가 1.2초 이상 유지됨: PID=" + pid);
                                return result;
                            }
                        }
                    }
                }

                if (candidatePid != 0 && !IsProcessAlive(candidatePid))
                {
                    string exitKey = "EXIT:" + candidatePid;
                    if (observedEvents.Add(exitKey))
                        result.LogLines.Add("RobloxPlayerBeta 후보가 생성 후 종료됨: PID=" + candidatePid);
                    candidatePid = 0;
                    candidateFirstSeen = DateTime.MinValue;
                }

                Thread.Sleep(100);
            }

            HashSet<int> finalRoblox = new HashSet<int>(GetProcessIds("RobloxPlayerBeta"));
            List<int> newFinal = finalRoblox.Where(pid => !baselineRoblox.Contains(pid) && (!requireNewPid || pid != firstRobloxPid)).ToList();

            if (newFinal.Count > 0)
            {
                result.Success = true;
                result.DetectedRobloxProcessId = newFinal[0];
                result.LogLines.Add("감시 종료 시 새 RobloxPlayerBeta 확인: PID=" + newFinal[0]);
                return result;
            }

            result.ErrorMessage = requireNewPid
                ? "두 번째 RobloxPlayerBeta.exe가 새 PID로 유지되지 않았습니다."
                : "첫 번째 RobloxPlayerBeta.exe가 새 PID로 유지되지 않았습니다.";
            result.LogLines.Add(result.ErrorMessage);
            return result;
        }

        public static int[] GetRobloxProcessIds()
        {
            return GetProcessIds("RobloxPlayerBeta");
        }

        private static int[] GetProcessIds(string processName)
        {
            Process[] processes = Process.GetProcessesByName(processName);
            try
            {
                return processes.Select(p => p.Id).ToArray();
            }
            finally
            {
                foreach (Process process in processes)
                    process.Dispose();
            }
        }

        private static bool IsProcessAlive(int pid)
        {
            try
            {
                using (Process process = Process.GetProcessById(pid))
                    return !process.HasExited;
            }
            catch
            {
                return false;
            }
        }

        private static string FormatIds(IEnumerable<int> ids)
        {
            int[] array = ids.ToArray();
            return array.Length == 0 ? "(없음)" : string.Join(", ", array);
        }
    }
}

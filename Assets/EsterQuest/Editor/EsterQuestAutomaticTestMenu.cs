using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EsterQuestAutomaticTestMenu
{
    private const string MenuPath =
        "Tools/EsterQuest/Run All Automatic Tests";
    private const string ReportLine = "Share this file with me: ";

    private static readonly StringBuilder Output = new StringBuilder();
    private static readonly object OutputLock = new object();
    private static Process runner;

    [MenuItem(MenuPath)]
    public static void RunAllAutomaticTests()
    {
        if (runner != null && !runner.HasExited)
        {
            EditorUtility.DisplayDialog("EsterQuest tests",
                "The automatic tests are already running.", "OK");
            return;
        }

        if (Application.platform != RuntimePlatform.WindowsEditor)
        {
            EditorUtility.DisplayDialog("EsterQuest tests",
                "This automatic test launcher currently requires Windows.", "OK");
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("EsterQuest tests",
                "Stop Play mode before starting the automatic tests.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        AssetDatabase.SaveAssets();

        string projectRoot = Path.GetFullPath(
            Path.Combine(Application.dataPath, ".."));
        string scriptPath = Path.Combine(projectRoot,
            "Run-EsterQuestTests.ps1");
        if (!File.Exists(scriptPath))
        {
            EditorUtility.DisplayDialog("EsterQuest tests",
                "The automatic test script is missing:\n" + scriptPath, "OK");
            return;
        }

        lock (OutputLock)
            Output.Length = 0;

        var startInfo = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" +
                scriptPath.Replace("\"", "\\\"") + "\"",
            WorkingDirectory = projectRoot,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        try
        {
            runner = new Process { StartInfo = startInfo };
            runner.OutputDataReceived += CaptureOutput;
            runner.ErrorDataReceived += CaptureOutput;
            runner.Start();
            runner.BeginOutputReadLine();
            runner.BeginErrorReadLine();
            EditorApplication.update += CheckForCompletion;
            UnityEngine.Debug.Log("EsterQuest automatic tests started. " +
                "The result will appear here when the run finishes.");
        }
        catch (Exception error)
        {
            EditorApplication.update -= CheckForCompletion;
            if (runner != null)
                runner.Dispose();
            runner = null;
            UnityEngine.Debug.LogException(error);
            EditorUtility.DisplayDialog("EsterQuest tests",
                "The automatic tests could not start. See the Console for details.",
                "OK");
        }
    }

    private static void CaptureOutput(object sender, DataReceivedEventArgs args)
    {
        if (args.Data == null)
            return;
        lock (OutputLock)
            Output.AppendLine(args.Data);
    }

    private static void CheckForCompletion()
    {
        if (runner == null || !runner.HasExited)
            return;

        EditorApplication.update -= CheckForCompletion;
        runner.WaitForExit();
        int exitCode = runner.ExitCode;
        runner.Dispose();
        runner = null;

        string output;
        lock (OutputLock)
            output = Output.ToString();

        string reportPath = null;
        foreach (string line in output.Split('\n'))
        {
            string trimmed = line.Trim();
            if (trimmed.StartsWith(ReportLine, StringComparison.Ordinal))
                reportPath = trimmed.Substring(ReportLine.Length);
        }

        if (reportPath != null && File.Exists(reportPath))
        {
            string summary = File.ReadAllLines(reportPath)[0];
            if (exitCode == 0)
                UnityEngine.Debug.Log(summary + "\n" + reportPath);
            else
                UnityEngine.Debug.LogError(summary + "\n" + reportPath);

            if (EditorUtility.DisplayDialog("EsterQuest automatic tests",
                    summary + "\n\nReport: " + reportPath,
                    "Show report", "Close"))
                EditorUtility.RevealInFinder(reportPath);
            return;
        }

        UnityEngine.Debug.LogError("EsterQuest automatic tests ended with " +
            "exit code " + exitCode + ".\n" + output);
        EditorUtility.DisplayDialog("EsterQuest automatic tests",
            "The test runner did not produce a report. See the Console for details.",
            "OK");
    }
}

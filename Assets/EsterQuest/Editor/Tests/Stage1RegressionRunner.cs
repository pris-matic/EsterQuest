using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

internal static class Stage1RegressionRunner
{
    private const string MenuPath =
        "Tools/EsterQuest/Stage 1/Run NPC and Dialogue EditMode Tests";

    [MenuItem(MenuPath)]
    private static void Run()
    {
        var callback = new ResultsCallback();
        TestRunnerApi runner = ScriptableObject.CreateInstance<TestRunnerApi>();
        runner.RegisterCallbacks(callback);

        try
        {
            runner.Execute(new ExecutionSettings(new Filter
            {
                testMode = TestMode.EditMode,
                assemblyNames = new[] { "Assembly-CSharp-Editor" }
            })
            {
                runSynchronously = true
            });
        }
        finally
        {
            runner.UnregisterCallbacks(callback);
            Object.DestroyImmediate(runner);
        }
    }

    [MenuItem(MenuPath, true)]
    private static bool CanRun()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    private sealed class ResultsCallback : ICallbacks
    {
        public void RunStarted(ITestAdaptor testsToRun) { }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor result) { }

        public void RunFinished(ITestResultAdaptor result)
        {
            var report = new StringBuilder();
            report.AppendLine(
                $"Stage 1 EditMode tests: {result.PassCount} passed, " +
                $"{result.FailCount} failed, {result.SkipCount} skipped");
            AppendResults(result, report);

            string reportPath = Path.GetFullPath(Path.Combine(
                Application.dataPath,
                "../Temp/Stage1RegressionResults.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, report.ToString());
            Debug.Log($"Stage 1 regression results saved: {reportPath}");
        }

        private static void AppendResults(
            ITestResultAdaptor result, StringBuilder report)
        {
            if (result.HasChildren)
            {
                foreach (ITestResultAdaptor child in result.Children)
                {
                    AppendResults(child, report);
                }
                return;
            }

            report.AppendLine($"{result.ResultState}: {result.FullName}");
            if (!string.IsNullOrWhiteSpace(result.Message))
            {
                report.AppendLine(result.Message);
            }
        }
    }
}

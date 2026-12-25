using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Alhaq.EditorTools
{
    /// <summary>
    /// The cloud check (.github/workflows/unity-check.yml): Unity can only call this once every script has compiled, then
    /// it runs the EditMode tests and writes Logs/selftest.txt, whose first line is «N passed, M failed».
    /// </summary>
    public static class Batch
    {
        public static void Verify()
        {
            int code = 1;
            try
            {
                var results = new Results();
                var api = ScriptableObject.CreateInstance<TestRunnerApi>();
                api.RegisterCallbacks(results);
                // synchronous: every test is a plain [Test], and the editor exits right after
                api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }) { runSynchronously = true });
                Directory.CreateDirectory("Logs");
                results.Lines.Insert(0, results.Passed + " passed, " + results.Failed + " failed");
                File.WriteAllLines("Logs/selftest.txt", results.Lines);
                code = results.Passed > 0 && results.Failed == 0 ? 0 : 1;
            }
            catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(code);
        }

        sealed class Results : ICallbacks
        {
            public int Passed, Failed;
            public readonly List<string> Lines = new List<string>();
            public void RunStarted(ITestAdaptor tests) { }
            public void RunFinished(ITestResultAdaptor result) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor r)
            {
                if (r.HasChildren || r.Test.IsSuite) return;
                if (r.TestStatus == TestStatus.Passed) Passed++;
                else if (r.TestStatus == TestStatus.Failed)
                {
                    Failed++;
                    Lines.Add("FAIL " + r.FullName + ": " + (r.Message ?? "").Replace('\n', ' '));
                }
            }
        }
    }
}

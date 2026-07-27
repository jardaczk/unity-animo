using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace DemonDragon.Tests
{
	/// <summary>
	/// Spustí Animo EditMode testy z menu a zapíše výsledky do Temp/animo-test-results.txt
	/// (relativně k projektu) — pro rychlé ověření bez otevírání Test Runner okna a pro tooling.
	/// </summary>
	public static class AnimoTestMenuRunner
	{
		const string ResultPath = "Temp/animo-test-results.txt";

		[MenuItem("DemonDragon/Run Animo Tests")]
		public static void Run()
		{
			if (File.Exists(ResultPath)) File.Delete(ResultPath);
			var api = ScriptableObject.CreateInstance<TestRunnerApi>();
			api.RegisterCallbacks(new Callbacks());
			api.Execute(new ExecutionSettings(new Filter
			{
				testMode = TestMode.EditMode,
				assemblyNames = new[] { "DemonDragon.Animo.Tests" }
			}));
		}

		class Callbacks : ICallbacks
		{
			readonly StringBuilder sb = new();

			public void RunStarted(ITestAdaptor testsToRun) { }

			public void RunFinished(ITestResultAdaptor result)
			{
				sb.AppendLine($"RESULT: {result.TestStatus} passed={result.PassCount} failed={result.FailCount} skipped={result.SkipCount}");
				File.WriteAllText(ResultPath, sb.ToString());
				Debug.Log($"Animo tests finished: {result.TestStatus} (passed {result.PassCount}, failed {result.FailCount})");
			}

			public void TestStarted(ITestAdaptor test) { }

			public void TestFinished(ITestResultAdaptor result)
			{
				if (result.Test.IsSuite) return;
				sb.AppendLine($"{result.TestStatus}: {result.Test.FullName}");
				if (result.TestStatus == TestStatus.Failed)
					sb.AppendLine($"    {result.Message}\n    {result.StackTrace}");
			}
		}
	}
}

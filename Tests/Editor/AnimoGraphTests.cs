using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;

namespace DemonDragon.Tests
{
	/// <summary>
	/// EditMode testy jádra: graf běží v DirectorUpdateMode.Manual, čas posouváme ručně
	/// přes graph.Evaluate(dt) + Tick(dt) — žádný play mód není potřeba.
	/// </summary>
	public class AnimoGraphTests
	{
		GameObject go;
		AnimoGraph graph;
		AnimationClip clipA, clipB, clipC;

		[SetUp]
		public void SetUp()
		{
			go = new GameObject("AnimoTest");
			var animator = go.AddComponent<Animator>();
			graph = new AnimoGraph(animator, "AnimoTest");
			graph.Graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
			clipA = MakeClip("A");
			clipB = MakeClip("B");
			clipC = MakeClip("C");
		}

		[TearDown]
		public void TearDown()
		{
			graph.Dispose();
			Object.DestroyImmediate(go);
			Object.DestroyImmediate(clipA);
			Object.DestroyImmediate(clipB);
			Object.DestroyImmediate(clipC);
		}

		/// <summary>Klip o délce 1 s (délku určuje poslední keyframe křivky).</summary>
		static AnimationClip MakeClip(string name, bool loop = false)
		{
			var clip = new AnimationClip { name = name };
			clip.SetCurve("", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, 1f));
			if (loop)
			{
				var settings = AnimationUtility.GetAnimationClipSettings(clip);
				settings.loopTime = true;
				AnimationUtility.SetAnimationClipSettings(clip, settings);
			}
			return clip;
		}

		void Step(float dt)
		{
			graph.Graph.Evaluate(dt);
			graph.Tick(dt);
		}

		[Test]
		public void FirstPlay_HasFullWeightImmediately()
		{
			var s = graph.Play(clipA, 0.25f);   // i s fade — není z čeho prolínat
			Assert.AreSame(s, graph.Current);
			Assert.AreEqual(1f, s.Weight, 1e-4f);
		}

		[Test]
		public void CrossFade_WeightsSumToOne_AndComplete()
		{
			var a = graph.Play(clipA);
			var b = graph.Play(clipB, 0.2f);
			Assert.AreEqual(0f, b.Weight, 1e-4f);

			Step(0.1f);   // polovina fadu
			Assert.AreEqual(0.5f, b.Weight, 1e-3f);
			Assert.AreEqual(0.5f, a.Weight, 1e-3f);
			Assert.AreEqual(1f, a.Weight + b.Weight, 1e-3f);

			Step(0.2f);   // fade dokončen
			Assert.AreEqual(1f, b.Weight, 1e-4f);
			Assert.IsFalse(a.IsValid, "doznělý stav má být zničen");
		}

		[Test]
		public void InterruptedFade_AllOldStatesFadeOut()
		{
			var a = graph.Play(clipA);
			var b = graph.Play(clipB, 0.2f);
			Step(0.1f);                          // a=0.5, b=0.5
			var c = graph.Play(clipC, 0.2f);     // přerušení uprostřed prolínačky
			Step(0.1f);                          // c=0.5, a+b=0.5
			Assert.AreEqual(0.5f, c.Weight, 1e-3f);
			Assert.AreEqual(1f, a.Weight + b.Weight + c.Weight, 1e-3f);
			Assert.Greater(a.Weight, 0f);
			Assert.Greater(b.Weight, 0f);

			Step(0.2f);                          // dokončeno — starých se zbavíme
			Assert.AreEqual(1f, c.Weight, 1e-4f);
			Assert.IsFalse(a.IsValid);
			Assert.IsFalse(b.IsValid);
		}

		[Test]
		public void ReplayFadingClip_ReusesState_AndKeepsTime()
		{
			var a = graph.Play(clipA);
			Step(0.5f);
			graph.Play(clipB, 0.2f);
			Step(0.1f);

			var a2 = graph.Play(clipA, 0.2f);    // návrat ke klipu, který ještě doznívá
			Assert.AreSame(a, a2, "stav se má převzít, ne vytvořit znovu");
			Assert.Greater(a2.Time, 0.5f, "čas se nesmí resetovat");

			Step(0.3f);
			Assert.AreEqual(1f, a2.Weight, 1e-3f);
		}

		[Test]
		public void InstantPlay_ReplacesImmediately()
		{
			var a = graph.Play(clipA);
			var b = graph.Play(clipB);           // fade 0
			Assert.AreEqual(1f, b.Weight, 1e-4f);
			Assert.IsFalse(a.IsValid);
		}

		[Test]
		public void EndEvent_FiresAfterClipEnd()
		{
			var s = graph.Play(clipA);
			int fired = 0;
			s.OnEnd = () => fired++;
			Step(0.5f);
			Assert.AreEqual(0, fired);
			Step(0.6f);                          // čas 1.1 > délka 1.0
			Assert.AreEqual(1, fired);
		}

		[Test]
		public void EndEvent_FiresAtStart_WhenPlayingBackwards()
		{
			var s = graph.Play(clipA);
			s.NormalizedTime = 0.5f;
			s.Speed = -1f;
			int fired = 0;
			s.OnEnd = () => fired++;
			Step(0.3f);                          // čas 0.2
			Assert.AreEqual(0, fired, "after step1: " + s.DebugState);
			Step(0.3f);                          // náraz na spodní hranici → playable se pozastaví jako "done"
			Assert.AreEqual(1, fired, "after step2: " + s.DebugState);
		}

		[Test]
		public void EndEvent_DoesNotFire_ForLoopingClip()
		{
			var loop = MakeClip("Loop", loop: true);
			try
			{
				var s = graph.Play(loop);
				int fired = 0;
				s.OnEnd = () => fired++;
				Step(2.5f);                      // dvě a půl smyčky
				Assert.AreEqual(0, fired);
				Assert.AreEqual(2, (int)s.NormalizedTime, "LoopedCount se počítá z neomezeného času");
			}
			finally { Object.DestroyImmediate(loop); }
		}

		[Test]
		public void LoopingReverse_WrapsTimeAndKeepsRunning()
		{
			var loop = MakeClip("Loop", loop: true);   // případ žebříku: ladderClimbVertical + Speed=-1
			try
			{
				var s = graph.Play(loop);
				s.Speed = -1f;
				Step(0.3f);
				Assert.AreEqual(0.7f, s.NormalizedTime, 1e-3f, "čas se má obtočit přes konec smyčky");
				Step(0.3f);
				Assert.AreEqual(0.4f, s.NormalizedTime, 1e-3f);
			}
			finally { Object.DestroyImmediate(loop); }
		}

		[Test]
		public void LoopingReverse_ReportsTheWrap_ForOneTickOnly()
		{
			var loop = MakeClip("Loop", loop: true);
			try
			{
				var s = graph.Play(loop);
				s.NormalizedTime = 0.5f;
				s.Speed = -1f;
				Step(0.3f);
				Assert.IsFalse(graph.ReverseLoopWrapped, "0.5 → 0.2, no wrap");
				Step(0.3f);
				Assert.IsTrue(graph.ReverseLoopWrapped, "0.2 → 0.9 wrapped; its root delta is a stride forward");
				Step(0.3f);
				Assert.IsFalse(graph.ReverseLoopWrapped, "only the tick that wrapped");
			}
			finally { Object.DestroyImmediate(loop); }
		}

		[Test]
		public void TimeOffset_SetAndGet()
		{
			var s = graph.Play(clipA);
			s.Time = 0.4f;
			Assert.AreEqual(0.4f, s.Time, 1e-4f);
			Assert.AreEqual(0.4f, s.NormalizedTime, 1e-4f);   // délka klipu je 1 s
		}

		[Test]
		public void PortsAreRecycled_NoUnboundedMixerGrowth()
		{
			for (int i = 0; i < 10; i++)
			{
				graph.Play(clipA);
				graph.Play(clipB);   // instant → starý stav se ničí a port vrací
			}
			Assert.LessOrEqual(graph.Mixer.GetInputCount(), 2);
		}
	}
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace DemonDragon
{
	/// <summary>
	/// Jádro přehrávače: PlayableGraph + mixer + cross-fade logika. Čisté C# nad Playables API,
	/// bez MonoBehaviour lifecycle — vlastník (komponenta <see cref="Animo"/> nebo test) volá
	/// <see cref="Tick"/> každý frame a <see cref="Dispose"/> na konci.
	/// Váhy všech stavů se normalizují na součet 1, takže přerušené prolínačky
	/// (rychlé změny stavů z FSM) doznívají korektně — všechny najednou, ne jen poslední.
	/// </summary>
	public class AnimoGraph : IDisposable
	{
		const float DestroyWeightEpsilon = 0.0001f;

		PlayableGraph graph;
		AnimationMixerPlayable mixer;
		readonly List<ClipState> states = new();
		readonly Stack<int> freePorts = new();
		ClipState current;

		/// <summary>Naposledy přehraný stav — ten, do kterého se právě prolíná (nebo který hraje).</summary>
		public ClipState Current => current;
		public PlayableGraph Graph => graph;
		internal AnimationMixerPlayable Mixer => mixer;
		public bool IsValid => graph.IsValid();

		public AnimoGraph(Animator animator, string name = "Animo")
		{
			graph = PlayableGraph.Create(name);
			graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
			mixer = AnimationMixerPlayable.Create(graph, 0);
			var output = AnimationPlayableOutput.Create(graph, name, animator);
			output.SetSourcePlayable(mixer);
			graph.Play();
		}

		public ClipState Play(AnimoClip definition)
		{
			var state = Play(definition.clip, definition.fadeDuration);
			if (state == null) return null;
			state.Speed = definition.speed;
			// NaN = nesahat na čas (navázat, pokud klip doznívá) — jinak start v daném normalizovaném čase
			if (!float.IsNaN(definition.normalizedStartTime))
				state.NormalizedTime = definition.normalizedStartTime;
			return state;
		}

		public ClipState Play(AnimationClip clip, float fadeDuration = 0f)
		{
			if (clip == null) { Debug.LogWarning("Animo: Play(null) — klip chybí, ignoruji."); return current; }

			// Reuse: pokud klip ještě hraje nebo doznívá, převezmeme jeho stav a fadneme zpět —
			// žádný restart času (chování shodné s Animancerem, na kterém závisí plynulost).
			var state = states.Find(s => s.Clip == clip);
			if (state == null)
			{
				state = new ClipState(this, clip, AcquirePort());
				states.Add(state);
				state.Weight = states.Count == 1 ? 1f : 0f;   // úplně první klip nemá z čeho fadovat
			}
			state.FadeDuration = fadeDuration;
			current = state;
			if (fadeDuration <= 0f) SnapToCurrent();
			return state;
		}

		/// <summary>
		/// V tomhle snímku se některý klip hraný pozpátku přetočil přes začátek smyčky. Root delta
		/// animátoru je pak nesmysl (celý krok dopředu místo kousku dozadu) a nesmí se použít.
		/// Platí od <see cref="Tick"/> do dalšího Ticku.
		/// </summary>
		public bool ReverseLoopWrapped { get; private set; }

		internal void MarkReverseLoopWrap() => ReverseLoopWrapped = true;

		/// <summary>Posune prolínačky a end-eventy o dt. Volat jednou za frame (dělá Animo.Update).</summary>
		public void Tick(float deltaTime)
		{
			ReverseLoopWrapped = false;
			if (current == null) return;
			foreach (var s in states) s.IntegrateReverse(deltaTime);
			if (current.Weight < 1f)
			{
				float w = current.FadeDuration <= 0f
					? 1f
					: Mathf.MoveTowards(current.Weight, 1f, deltaTime / current.FadeDuration);
				current.Weight = w;

				// zbytek váhy (1-w) rozdělíme mezi doznívající stavy v poměru jejich vah → součet je vždy 1
				float othersSum = 0f;
				foreach (var s in states) if (s != current) othersSum += s.Weight;
				if (othersSum > 0f)
				{
					float scale = (1f - w) / othersSum;
					foreach (var s in states) if (s != current) s.Weight *= scale;
				}
			}
			DestroyFadedOut();
			FireEndEvent();
		}

		public void Dispose()
		{
			states.Clear();
			freePorts.Clear();
			current = null;
			if (graph.IsValid()) graph.Destroy();
		}

		int AcquirePort()
		{
			if (freePorts.Count > 0) return freePorts.Pop();
			int port = mixer.GetInputCount();
			mixer.SetInputCount(port + 1);
			return port;
		}

		void SnapToCurrent()
		{
			current.Weight = 1f;
			for (int i = states.Count - 1; i >= 0; i--)
				if (states[i] != current) DestroyState(states[i]);
		}

		void DestroyFadedOut()
		{
			for (int i = states.Count - 1; i >= 0; i--)
				if (states[i] != current && states[i].Weight <= DestroyWeightEpsilon)
					DestroyState(states[i]);
		}

		void DestroyState(ClipState state)
		{
			graph.Disconnect(mixer, state.Port);
			freePorts.Push(state.Port);
			state.DestroyPlayable();
			states.Remove(state);
		}

		void FireEndEvent()
		{
			// Volá se každý frame, dokud je nesmyčkovaný current za koncem — handler typicky přehraje
			// další klip (current se změní), čímž volání ustane. Parita s Animancer end eventem.
			if (current == null || !current.IsValid || current.OnEnd == null || current.IsLooping) return;
			float nt = current.NormalizedTime;
			// pozpátku dojede čas přesně na 0 (IntegrateReverse ho tam zastaví)
			bool ended = current.Speed >= 0f ? nt >= 1f : nt <= 0f;
			if (ended) current.OnEnd.Invoke();
		}
	}
}

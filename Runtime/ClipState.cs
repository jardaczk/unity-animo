using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace DemonDragon
{
	/// <summary>
	/// Handle jednoho přehrávaného klipu v <see cref="AnimoGraph"/> — čas, rychlost, váha, end-event.
	/// Po úplném odeznění je playable zničen a handle přestane být <see cref="IsValid"/>.
	/// </summary>
	public class ClipState
	{
		readonly AnimoGraph owner;
		AnimationClipPlayable playable;
		float weight;
		float speed = 1f;

		public AnimationClip Clip { get; }
		internal int Port { get; }

		/// <summary>Délka fadu, se kterou byl stav naposledy přehrán (nastavuje Play).</summary>
		public float FadeDuration { get; internal set; }

		/// <summary>
		/// Volá se každý frame, dokud je tento (nesmyčkovaný) klip aktuální a za koncem —
		/// handler typicky přehraje další klip, čímž se volání zastaví.
		/// </summary>
		public Action OnEnd { get; set; }

		internal ClipState(AnimoGraph owner, AnimationClip clip, int port)
		{
			this.owner = owner;
			Clip = clip;
			Port = port;
			playable = AnimationClipPlayable.Create(owner.Graph, clip);
			playable.SetApplyFootIK(false);   // 2D projekt — humanoid foot IK nikdy nechceme
			playable.SetApplyPlayableIK(false);
			owner.Graph.Connect(playable, 0, owner.Mixer, port);
		}

		public bool IsValid => playable.IsValid();
		public bool IsPlaying => IsValid;
		public bool IsLooping => Clip.isLooping;
		public float Length => Clip.length;

		public float Weight
		{
			get => weight;
			internal set
			{
				weight = Mathf.Clamp01(value);
				owner.Mixer.SetInputWeight(Port, weight);
			}
		}

		public float Time
		{
			get => IsValid ? (float)playable.GetTime() : 0f;
			set { if (IsValid) playable.SetTime(value); }
		}

		public float NormalizedTime
		{
			get => Length > 0f ? Time / Length : 0f;
			set => Time = value * Length;
		}

		/// <summary>
		/// Záporná rychlost = přehrávání pozpátku. Playables ale čas pod nulu neintegrují
		/// (čas tiše zamrzne), takže reverse řídí AnimoGraph.Tick sám: playable dostane speed 0
		/// a čas mu nastavujeme explicitně (viz <see cref="IntegrateReverse"/>).
		/// </summary>
		public float Speed
		{
			get => speed;
			set
			{
				speed = value;
				if (IsValid) playable.SetSpeed(value < 0f ? 0f : value);
			}
		}

		/// <summary>Ruční integrace času pro záporné rychlosti — volá AnimoGraph.Tick každý frame.</summary>
		internal void IntegrateReverse(float deltaTime)
		{
			if (!IsValid || speed >= 0f) return;
			float t = Time + speed * deltaTime;
			if (IsLooping)
			{
				// smyčka: drž čas v [0, Length). Skok z 0 na konec ale animátor čte jako celý krok
				// *dopředu* (kořen z konce cyklu mínus kořen ze začátku), proto to graf ohlásí a
				// RootMotion2D tenhle snímek zahodí.
				if (t < 0f) { t += Length; owner.MarkReverseLoopWrap(); }
			}
			else t = Mathf.Max(0f, t);                    // jednorázový klip: zastav na začátku
			Time = t;
		}

		internal string DebugState => IsValid
			? $"t={playable.GetTime():F3} state={playable.GetPlayState()} speed={speed:F2}"
			: "invalid";

		internal void DestroyPlayable()
		{
			OnEnd = null;
			if (playable.IsValid()) playable.Destroy();
		}
	}
}

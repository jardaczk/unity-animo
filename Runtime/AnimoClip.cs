using System;
using UnityEngine;

namespace DemonDragon
{
	/// <summary>
	/// Definice přehrání klipu (náhrada Animancer ClipTransition) — inline serializovatelná,
	/// pro použití přímo v polích komponent a ScriptableObjectů (viz též <see cref="AnimoClipAsset"/>).
	/// </summary>
	[Serializable]
	public class AnimoClip
	{
		public AnimationClip clip;
		[Min(0)] public float fadeDuration = 0.25f;
		public float speed = 1f;
		[Tooltip("0–1 = začni v tomto normalizovaném čase; NaN = nesahat na čas (navázat, pokud klip doznívá).")]
		public float normalizedStartTime = 0f;
	}
}

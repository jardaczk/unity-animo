using UnityEngine;

namespace DemonDragon
{
	/// <summary>Definice přehrání klipu jako asset (náhrada Animancer TransitionAsset).</summary>
	[CreateAssetMenu(menuName = "DemonDragon/Animo Clip", fileName = "AnimoClip")]
	public class AnimoClipAsset : ScriptableObject
	{
		[SerializeField] AnimoClip data = new();
		public AnimoClip Data => data;
		public AnimationClip Clip => data.clip;
	}
}

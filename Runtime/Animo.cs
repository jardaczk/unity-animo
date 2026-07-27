using UnityEngine;

namespace DemonDragon
{
	/// <summary>
	/// Komponenta-přehrávač animací nad Playables API (náhrada za AnimancerComponent).
	/// Animator zůstává na objektu bez controlleru — přes něj jde výstup grafu, root motion,
	/// animation eventy klipů i 2D rig (SpriteSkin/SpriteResolver). Animo do něj hraje
	/// vlastním PlayableGraphem (<see cref="AnimoGraph"/>).
	/// </summary>
	[RequireComponent(typeof(Animator))]
	[DisallowMultipleComponent]
	[AddComponentMenu("DemonDragon/Animo")]
	public class Animo : MonoBehaviour
	{
		AnimoGraph graph;

		/// <summary>Jádro grafu — pro testy a pokročilé použití.</summary>
		public AnimoGraph Graph => graph;
		public ClipState Current => graph?.Current;

		public ClipState Play(AnimationClip clip, float fadeDuration = 0f) => graph.Play(clip, fadeDuration);
		public ClipState Play(AnimoClip definition) => graph.Play(definition);
		public ClipState Play(AnimoClipAsset asset) => graph.Play(asset.Data);

		void OnEnable()
		{
			graph ??= new AnimoGraph(GetComponent<Animator>(), name);
			if (!graph.Graph.IsPlaying()) graph.Graph.Play();
		}

		void Update() => graph.Tick(Time.deltaTime);

		void OnDisable()
		{
			if (graph is { IsValid: true }) graph.Graph.Stop();
		}

		void OnDestroy()
		{
			graph?.Dispose();
			graph = null;
		}
	}
}

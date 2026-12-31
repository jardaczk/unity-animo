using UnityEngine;

namespace DemonDragon
{
	/// <summary>
	/// Komponenta-přehrávač animací nad Playables API (náhrada za AnimancerComponent).
	/// Animator zůstává na objektu — přes něj jde výstup grafu, root motion,
	/// animation eventy klipů i 2D rig (SpriteSkin/SpriteResolver). Animo do něj hraje
	/// vlastním PlayableGraphem (<see cref="AnimoGraph"/>).
	/// <para>
	/// Animator Controller v Animatoru smí zůstat přiřazený — Animation window bez něj
	/// neumí klipy na objektu editovat. V runtime ho ale Animo při <see cref="OnEnable"/>
	/// odstraní, dřív než vznikne graf: dva zdroje animace na jednom Animatoru by se přebíjely.
	/// </para>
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
		/// <inheritdoc cref="AnimoGraph.ReverseLoopWrapped"/>
		public bool ReverseLoopWrapped => graph != null && graph.ReverseLoopWrapped;

		public ClipState Play(AnimationClip clip, float fadeDuration = 0f) => graph.Play(clip, fadeDuration);
		public ClipState Play(AnimoClip definition) => graph.Play(definition);
		public ClipState Play(AnimoClipAsset asset) => graph.Play(asset.Data);

		void OnEnable()
		{
			var animator = GetComponent<Animator>();

			// Před vytvořením grafu, ne po něm: přiřazení controlleru Animator rebinduje,
			// a rebind po AnimationPlayableOutput.Create by mohl výstup grafu odvázat.
			// Podmíněně, protože i zápis null do prázdného pole rebind spouští.
			if (animator.runtimeAnimatorController != null)
				animator.runtimeAnimatorController = null;

			graph ??= new AnimoGraph(animator, name);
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

using System;
using UnityEngine;

namespace DemonDragon
{
	/// <summary>
	/// Přenáší root motion z Animatoru na Rigidbody2D — pozicí (MovePosition) nebo rychlostí,
	/// podle <see cref="Mode"/> přepínaného per-state (útok, dodge, corner climb).
	/// Funguje i s Playables grafem (Animo): OnAnimatorMove volá Animator bez ohledu na to,
	/// kdo do něj hraje.
	/// </summary>
	[RequireComponent(typeof(Rigidbody2D))]
	[RequireComponent(typeof(Animator))]
	public class RootMotion2D : MonoBehaviour
	{
		public enum ApplyMode { Disabled, PositionXY, VelocityX, VelocityXY }

		Rigidbody2D rb;
		Animator animator;
		Animo animo;
		ApplyMode mode;
		Action applyStrategy;

		// Root pohyb nasbíraný od posledního fyzikálního kroku, a herní čas, za který vznikl.
		Vector2 deltaPosition;
		float deltaTime;

		// Poslední spočtená rychlost. Drží se mezi vzorky, aby krok bez nového vzorku (render běží
		// pomaleji než fyzika) nezpůsobil škubnutí na nulu.
		Vector2 rootVelocity;

		/// <summary>Rychlost odvozená z root motion — v jednotkách za herní sekundu, nezávisle na timeScale.</summary>
		public Vector2 AnimatorVelocity => rootVelocity;

		public ApplyMode Mode
		{
			get => mode;
			set
			{
				if (mode == value) return;
				mode = value;
				// Vynulovat vše, co patří předchozímu klipu. Ve snímku, kdy se klip mění, hlásí animátor
				// deltu naměřenou mezi dvěma nesouvisejícími klipy — a ta se sem nesmí dostat.
				deltaPosition = Vector2.zero;
				deltaTime = 0f;
				rootVelocity = Vector2.zero;
				applyStrategy = mode switch
				{
					ApplyMode.PositionXY => RootMotionXY,
					ApplyMode.VelocityX => VelocityX,
					ApplyMode.VelocityXY => VelocityXY,
					_ => null   // anything else = Disabled
				};
			}
		}

		void Awake()
		{
			rb = GetComponent<Rigidbody2D>();
			animator = GetComponent<Animator>();
			TryGetComponent(out animo);
		}

		// Posun něčeho, co postavu veze (pohyblivá plošina), který ještě čeká na připočtení.
		Vector2 carry;

		/// <summary>
		/// Přidá k root motion posun navíc, ve světových jednotkách. Režim <see cref="ApplyMode.VelocityXY"/>
		/// ho celý spotřebuje v nejbližším fyzikálním kroku; do té doby čeká, takže nezáleží na pořadí skriptů.
		/// </summary>
		public void AddCarry(Vector2 displacement) => carry += displacement;

		/// <summary>Zahodí nespotřebovaný posun z <see cref="AddCarry"/>.</summary>
		public void ClearCarry() => carry = Vector2.zero;

		void RootMotionXY() => rb.MovePosition(rb.position + deltaPosition);
		void VelocityX() => rb.linearVelocityX = rootVelocity.x;
		void VelocityXY()
		{
			rb.linearVelocity = rootVelocity + carry / Time.fixedDeltaTime;
			carry = Vector2.zero;
		}

		// --- Proč ne animator.velocity ---
		// Tady dřív stálo `animator.velocity / Time.timeScale` a to dělení nebylo omyl — bez něj se při
		// zpomaleném čase postava plazila. Bylo to ale léčení příznaku: Animo posouvá PlayableGraph
		// škálovaným Time.deltaTime, takže animace se zpomaluje správně, jenže hodnota, kterou animátor
		// vrací jako `velocity`, je timeScalem podělená ještě jednou. Dělení to vracelo zpátky — a při
		// timeScale 1 nedělalo nic, proto se zdálo, že jde jen o „fix zpomalení".
		//
		// Poměr níž žádnou takovou hodnotu nepoužívá. Ptá se jen: *o kolik se animace posunula* a *za
		// kolik herního času*. Oba čitatel i jmenovatel jsou škálované stejně, takže se timeScale vykrátí
		// sám a výsledek je rychlost v jednotkách za herní sekundu — přesně to, co fyzika integruje.
		// Stejně tak vypadne závislost na snímkové frekvenci: děje se to za skutečně uplynulý čas, ne za
		// „jeden snímek".

		void FixedUpdate()
		{
			if (deltaTime > 0f)
			{
				rootVelocity = deltaPosition / deltaTime;
				deltaTime = 0f;
			}
			applyStrategy?.Invoke();
			deltaPosition = Vector2.zero;
		}

		void OnAnimatorMove()
		{
			// Krok zpět přes začátek smyčky: delta je celý cyklus dopředu. Snímek se vynechá, takže
			// fyzika drží poslední rychlost — couvání pokračuje plynule (např. ustupující mág).
			if (animo != null && animo.ReverseLoopWrapped) return;
			deltaPosition += (Vector2)animator.deltaPosition;
			deltaTime += Time.deltaTime;
		}
	}
}

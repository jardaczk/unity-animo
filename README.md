# Animo

Lehký přehrávač animací nad Unity **Playables API** - pro potřeby DemonDragon her. Stavovou logiku vlastní `eu.demondragon.statemachine`, Animo jen přehrává.

## Co umí

- `animo.Play(clip)` / `animo.Play(animoClip)` — přehrání klipu na povel, s cross-fade (`fadeDuration`).
- Korektní **přerušené prolínačky**: při rychlých změnách stavů doznívají všechny předchozí klipy, váhy se normalizují na součet 1.
- Opětovné `Play` doznívajícího klipu stav **převezme** (žádný restart času) a fadne zpět.
- `ClipState` handle: `Time`, `NormalizedTime` (get/set), `Speed` (i záporná — reverse), `Length`, `Weight`, `OnEnd`.
- `AnimoClip` (inline serializovatelná definice: clip + fade + speed + start time) a `AnimoClipAsset` (totéž jako ScriptableObject).
- `RootMotion2D` — přenos root motion z Animatoru na `Rigidbody2D` (pozicí či rychlostí), přepínáno per-state.

## Použití

```csharp
[SerializeField] AnimoClipAsset run;
Animo animo = GetComponent<Animo>();

animo.Play(run);                       // cross-fade podle definice v assetu
animo.Play(clip, fadeDuration: 0.1f);  // přímo klip
animo.Current.OnEnd = () => animo.Play(idleClip, 0.2f);
```

`Animo` vyžaduje `Animator` (bez controlleru) na témže objektu — přes něj jde výstup grafu, root motion, animation eventy klipů i 2D rig (SpriteSkin/SpriteResolver).

## Poznámky

- `OnEnd` se volá každý frame, dokud je aktuální nesmyčkovaný klip za koncem — handler typicky přehraje další klip, čímž volání ustane.
- Foot IK je vypnutý (2D projekt, žádné humanoid rigy).
- Testy: `Tests/Editor` (EditMode, NUnit) — jádro `AnimoGraph` je testovatelné bez play módu (`DirectorUpdateMode.Manual` + `graph.Evaluate`).
- Smyčkový klip pozpátku (`Speed < 0`) se přetáčí ručně; ve snímku přetočení je `ReverseLoopWrapped` true a `RootMotion2D` jeho root deltu zahodí (od 1.2.1). Bez toho byl každý cyklus couvání jeden skok o celý krok dopředu.

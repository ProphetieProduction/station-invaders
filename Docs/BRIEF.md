# Station Invaders — Project brief

*PICO Space Program · Prophétie Production · brief v1, 21 December 2026 · task T-000805*
*Follows section 19 of `Sources/Master_Templates/Game/Template Game.md` (portable edition 2.1). Design source: [`station-invaders-level-design.md`](station-invaders-level-design.md) (v3 final, 21 December 2026), which prevails on any minor divergence.*

A blank marked **to be defined** stays open for Steve's review; nothing here is invented to fill it. Production decisions made by Steve are marked as such.

---

## 1. Section 19 form

- **Game name, version, owner and milestone:** Station Invaders, pre-production (no build yet). Owner: Steve Martineau / Prophétie Production, who keeps 100 % of the intellectual property. Project lead: Arthur (PICO). Milestone: deliverable slice due **1 February 2027, 15:00 Eastern**.
- **What does the player want to do again after five minutes?** Move a 6 cm translucent glue through a huge station nave, stay near life inside the mobile biological bubbles of the crew, read the humans' gestures and gibberish, and use small diversions to bring a human, and the bubble around them, where the glue needs them.
- **First minute, core action, feedback, reward, retry and stopping point:**
  - First minute: the intro in the sample-collection airlock (chapter 1). A small family of glues drifts in the golden clouds of Venus; a collection arm or probe draws in the glue's young; the adult glue clings to the container and enters the nave with it; the humans carry the container to the Halden Instruments lab and lock the young in **R-12**, high up. The glue is left alone, tiny, and hears or feels the young one's resonance. No text.
  - Core action: soft crawling on contact, dynamic throws from perch to perch, floating with the buoyancy bladder, shape change.
  - Feedback: the body of the glue, colour, sound and vibration; outside a biological bubble a soft cold veil grows at the edges of vision and the organic heartbeat slows. No heavy HUD.
  - Reward: reaching the next refuge, drawing a human toward R-12, and finally opening R-12 and freeing the young.
  - Retry: no violent death. After strong discomfort outside a bubble, or after being caught by the magnetic cleaner robot, the glue is gently brought back to the last safe refuge.
  - Stopping point of the slice: R-12 opens and the young is freed; end of slice.
- **First playable scene and one unforgettable moment:**
  - First playable scene: the sample-collection airlock and the Halden lab end of the nave, with one human carrying a biological bubble, one plant refuge, and the glue's soft movement and throws.
  - Unforgettable moment: the twist "Ah, you were there?". The tutorial lets the player believe that being seen is dangerous; the first time the glue is seen in the open, the human greets it kindly in gibberish, taking it for a leftover of bio-polymer gel or a small toy.
- **Player scale, route, alternate approach, recovery and change of conditions:**
  - Scale: glue about 6 cm, its young about 2.5–3 cm, humans 1.75 m; nave 24 m (X) × 14 m (Y) × 12 m (Z), octagonal vault, 6 bays of 4 m, 3 living heights (floor z = 0, middle catwalks z ≈ 4 m, high catwalks z ≈ 8 m); curved panoramic bay on the +Y side, 18 × 7 m. Origin at the centre of the floor, +X along the length, +Y toward the bay, +Z up.
  - Route: from the sample airlock (−X, low level) through the Halden lab to R-12, perched at z ≈ 8.5 m. Perches H01–H20 from v2 are kept; H21 (sample airlock rim), H22 (coffee station), H23 (mini-greenhouse edge) and H24 (electrical node, Bromo rack) are added.
  - Alternate approach: plants in jars (about 1 m refuge) and mini-greenhouses or the vertical greenhouse (about 2.5 m) act as relays between two human bubbles; diversions and small sabotages attract a human toward an isolated zone such as R-12.
  - Recovery: return to the last safe refuge; detours caused by the cleaner robot are comic, never lethal.
  - Change of conditions: the three watch shifts move the crew, and therefore the bubbles (see section 8 of the level design).
- **In scope, deliberately deferred, constraints and game jam reuse permissions:**
  - In scope (deliverable slice): the whole nave with its 6 islands and the sample airlock; the intro; soft movement, throws, shape change (squeeze in, camouflage, express), buoyancy bladder; mobile biological bubble and discomfort outside it; the 3 watch shifts; coffee absorption and coffee puddles; simple electric charge; the magnetic cleaner robot; the twist; basic diversions and small sabotages to draw a human toward R-12; opening R-12 and freeing the young; gibberish, VR comfort, accessibility options; reflection gag on at least 2 surfaces (RF2, RF4). Target: a complete experience of 20 to 40 minutes, playable end to end on the PICO OS 6 emulator.
  - Deliberately deferred (full bible, after the slice): several specimens or young to find; deeper "seduce" shape and relationships with each crew member; full chameleon; all 5 reflective surfaces and gag variants; glue equipment and ability combinations (coffee + charge, buoyancy + infiltration); several cleaner robots and advanced routines; what happens after the release; other modules of the relay station.
  - Constraints: zero real brand (section 3 below); technical budgets in the performance line below; do not show or explain the Sword, Odette, the causes of the Change or the nature of the astral.
  - Game jam reuse permissions: to be defined (review the contest rules on reused material before importing any existing asset).
- **Reference hardware, target FPS, slow-frame limit, route and loading budget:**
  - Reference hardware: PICO OS 6 headset, run on the PICO OS 6 emulator for the slice; exact device model to be defined.
  - Target FPS and slow-frame limit: to be defined.
  - Scene budgets from the level design: ≤ 150 000 rendered triangles (exterior and skybox included); ≤ 12 materials; lighting baked + 1 warm directional (bay) + ≤ 2 point lights; ≤ 6 puddles and 1–2 cleaner robots at once; reflections limited to the RF surfaces; ≤ 150 draw calls; Venus skybox as a cubemap or simple cloud shader, no costly volumetrics.
  - Loading budget: to be defined.
- **Input devices, camera states, obstruction behavior and transitions:**
  - Input devices: headset controllers; exact mapping to be defined.
  - Camera: at the glue's eye, about 4–6 cm from the surface; near clip about 0.5 cm.
  - Comfort: vignette during throws and drifts; progressive horizon realignment; snap turning.
  - Obstruction behavior and transitions between camera states: to be defined.
- **Available settings and proof of effect for each:** accessibility options are in the slice scope; the list of settings and the proof of effect for each are to be defined.
- **Save types, safe points, recovery, migration and test isolation:** to be defined. Candidate safe points, not decided: the last safe refuge.
- **Visual direction, animation contacts, audio perspective and mood:**
  - Palette (linear RGB / sRGB): enamel 0.395 / 0.041 / 0.019 #A93926; graphite 0.033 / 0.029 / 0.026 #33302D; steel 0.58 / 0.56 / 0.51 #C8C5BD; rubber 0.02 / 0.019 / 0.018 #272624; ivory 0.73 / 0.67 / 0.55 #DED6C4; signal 0.68 / 0.063 / 0.018 #D74724 (controls only). +10 % saturation.
  - Venus: gold, cream, amber, copper; warm light coming from the bay. Accents: orange rail of the suitports, pale aqua-mint of the glue and its young, soft green of the greenhouses, brown of the coffee.
  - Glue: translucent, slightly iridescent, pale aqua-mint, large expressive eyes.
  - Mood: warm, immense, comic and tender; familiar yet slightly uncomfortable living corner.
  - Animation contacts: soft contact movement (about 0.15 m/s cruise); throws: small hop 0.6 m/s, current 1.5 m/s, long 3.0 m/s, great 4.5 m/s (7–10 m); floating rise/descent ≤ 0.3 m/s.
  - Audio perspective: at glue scale; the crew speaks expressive gibberish; shift changes are signalled by interior light, shipboard sounds and crew behaviour, never by text. Music and sound design details: to be defined.
- **Lore, era, rules, visual references and local deviations:** Prophétie, 2049. See section 2 (anchoring) and section 3 (deviations). Visual references: `Docs/refs/`, where `ref-07-venus-baie-2049.png` prevails for the Venus skybox and warm lighting; ref-01, ref-03 and ref-05 show Earth, replaced by Venus in v3.
- **Production resources for each playable action, including dependencies implicit in the scene:**
  - Locomotion: glue model and rig, perch points H01–H24, throw arcs, buoyancy, squeeze gaps (2–4 cm), VR comfort.
  - Biological bubble: crew characters with routines per shift, plants in jars, mini-greenhouses, vertical greenhouse, discomfort feedback (vignette, sound).
  - Coffee: coffee station, cups and floating drops, puddles, speed boost.
  - Electric charge: electrical nodes (`Prop_ElecNode`), crackle effect, doors, R-12 lock.
  - Cleaner robot: magnetic robot moving on floors, walls, catwalks and vault surfaces, attraction to puddles.
  - Objective: R-12 container, the young, lab access held by Soo-jin.
  - Inhabitants: Mara (maintenance chief), Idris (technician), Soo-jin (analyst), Pip (station Comp, a Guardian CP-04 orb), the magnetic cleaner robot.
  - Existing production: 3D sources and exports in the 3D source folder (task T-000804, in progress). Availability of each resource: to be checked during production.
- **Reuse IDs or fabrication inputs per missing resource, parts and pivots for hard surfaces, motion tests, contact sheets and art review against the selected lore:** to be defined. Hard-surface station props may use the Workshop fabrication path (parts and pivots, then 3D source, export, contact and motion checks, visual review), to be confirmed by the project lead.
- **Optional Workshop outputs, automation and review process:** production is coordinated through the Workshop queue; review by the PICO project lead (Arthur) and approval by Steve. Details: to be defined.
- **Expected deliverable, launch instructions, test evidence and approval owner:**
  - Deliverable: the playable slice described above, packaged for the PICO OS 6 emulator, with its public source repository. Submission deadline 1 February 2027, 15:00 Eastern.
  - Launch and test instructions: to be written once a build exists (see `README.md`, "Testing").
  - Test evidence: playtest record below, empty until a build exists.
  - Approval owner: Steve Martineau.
- **Studio logos at the opening, in order (name, duration of 2 to 4 s, video ident yes or no):** to be defined.
- **Game intro (duration, yes or no):** yes, the sample-collection airlock sequence (chapter 1); duration to be defined.
- **Target platforms (computer, console, handheld device):** standalone VR headset running PICO OS 6; emulator used for development and testing.
- **English baseline and supported language tags for interface, subtitles, voices and exports:** English baseline. The game has no dialogue and no text in play; supported language tags to be defined.
- **Language selection, fallback order, script coverage, locale formatting and review owners:** to be defined.
- **Approved naming, geographic and cultural references, if relevant:** in-universe names only: Meridian (Venus orbital station; Terminus is the Martian colony), Bromo, Halden Instruments, Talla, Guardian (Pip), and the crew names Mara, Idris, Soo-jin. Venus above the clouds is Steve's choice for v3 (see section 2).
- **Intended markets, distribution channels and separate review checklist:** contest submission for the PICO Space Program; other markets and channels to be defined.
- **Verified official .com domain, if available:** none verified; left blank.
- **Controller supported (yes or no):** yes, headset controllers.
- **Difficulty levels offered:** to be defined.
- **Menu colors, frames and backdrops:** to be defined; the template asks for a backdrop specific to the game, never a solid colour.
- **Fonts:** to be defined.
- **Atmosphere of each screen:** to be defined.
- **Playable character, default camera, mouse-wheel zoom kept (yes or no):** the glue; first-person camera at glue scale; mouse-wheel zoom not applicable to a headset, kept: no (to be confirmed).
- **Where relevant, actor version, role, look by scene or era, and edition-specific substitutions with reasons:** crew looks: to be defined. Personal photos, if any are used, must be stylised, silhouettes or blurred portraits, not identifiable.
- **Team and acknowledgments for the credits:** to be defined.
- **Online services, accounts, purchases, achievements, anti-cheat:** none planned; to be confirmed.
- **Personal information collected:** none planned; to be confirmed.
- **Target rating process and content descriptors per market and platform:** to be defined.
- **Minimum and recommended specifications:** to be defined (standalone headset; emulator for testing).
- **Support contact (given in the store listing, never in this file):** not recorded here, as the template requires.

---

## 2. Anchoring in Prophétie 2049 (no authority over canon)

This game borrows names and ideas from the Prophétie universe. It is a game proposal: **nothing in this brief or in the level design changes the canon**. Only Steve can write a new element into the universe sources (`premises.md`).

| Element | What the lore says | Use in the nave | Canon status |
|---|---|---|---|
| Terminus | Martian city, more than 10 000 inhabitants in 2046 | The nave belongs to the **Meridian** relay / study station, above Venus. Terminus stays the Martian colony only. | Name set by Steve (27 Dec 2026) |
| Venus | Not mentioned in the lore | Steve's choice for v3: golden, cream and amber clouds seen through the bay. | **Proposal, no authority over canon** |
| Outside the biosphere | Life gives shelter; a mage fully open to the astral beyond Earth's living field risks losing bearings and reason almost at once. Whether a living cabin can offer shelter stays an open question. | Basis of the biological bubble: the glue, a sensitive being, holds on only near life. The game never says why; it makes it felt. | Interpretation for the game; the open question stays open |
| 2049, "the theory" | Publication of the unified theory of mana | Discreet nod: an offprint in the Halden lab. | Existing |
| Halden Instruments | Instruments that detect the presence of mana | Halden lab: measuring instruments, containers, including R-12. | Existing name |
| Bromo | European computing constellation | Computing racks. | Existing name |
| Talla | Seats, harnesses and equipment sized for metatypes | Seats and harnesses in several sizes. | Existing name |
| Terminus suitports | Rear-entry suitports, orange rail, green light | EVA airlock. | Existing |
| Guardian (CP-04) | Sphere of light, local hub, microphone, camera | Pip, the station Comp. | Existing |

No spoiler: the nave neither shows nor explains the Sword, Odette, the causes of the Change or the nature of the astral. The "astral cold" felt by the glue stays a sensation, never an explanation.

---

## 3. Deviations from the Game Template and the Rulebook

Following Rulebook Template section 10, a game records only its deviations, each with a reason and a status (proposed or approved). What is not listed applies as written. The game does not change any rule in the books.

| # | Source and section | Default | Deviation in Station Invaders | Reason | Status |
|---|---|---|---|---|---|
| D-01 | Game Template, international scope and English default | Interface text and authored content in English | No written or spoken text in play: everything goes through gaze, sound and movement; the crew speaks gibberish. Menus and settings, if they carry text, keep the English baseline. | Design direction of the level design v3 (zero dialogue). | Proposed (design validated by Steve; deviation record to be confirmed) |
| D-02 | Game Template §11, in-game interface and learning | Interface and learning aids | No heavy HUD; the bubble state is shown by the glue's body, colour, sound and vibration, and refuges glow softly so they can be spotted from afar. | Immersion at glue scale; design v3. | Proposed |
| D-03 | Game Template §1–§4, opening and menus | Desktop-style menus, skip keys, pointer hover | Menus in VR, navigated with headset controllers; layout to be defined. | Headset platform. | Proposed |
| D-04 | Game Template, first playable and reference scene | A room where the player walks, interacts, saves and exits | The first playable scene is the sample airlock and the Halden lab end, exercising the glue loop (move, stay near life, retry at a refuge). | The actual game loop is the glue's, not a walking character's. | Proposed |
| D-05 | Game Template §19, mouse-wheel zoom | Mouse-wheel zoom | Not applicable on a headset. | Platform. | Proposed |
| D-06 | Rulebook (Prophétie rules) | Rules as written | No numbered rule deviation identified: the slice uses no tabletop rules directly. The biological bubble is a game interpretation of a lore passage, not a rule change. | Checked against the level design v3. | Proposed |

Contest constraint recorded as a project rule, not a deviation: **zero real brand**. The contest rules forbid commercial advertising and third-party branding, and any depiction of identifiable people other than the entrants. No real logo, brand, company or service name on props, crates, suits, screens or sounds. The magnetic cleaner robot is a generic station robot; no brand name or logo appears in the game. Only in-universe names are used: Meridian, Bromo, Halden Instruments, Talla.

---

## 4. Source selection

- **Activity, point of view and first consequential choice:** a 6 cm glue from the clouds of Venus infiltrates the great nave to find its young, taken by mistake and locked in R-12. First consequential choice: which human bubble or plant refuge to follow first after the intro.
- **Setting passage, date, local conditions and what each witness knows:** Prophétie, 2049, Meridian relay station above the clouds of Venus. The crew believes the glue to be a leftover of bio-polymer gel or a small toy; the glue does not speak and does not understand humans.
- **Rule IDs and resolution of an uncertain outcome:** none cited; see D-06.
- **Catalogue references, alternatives and what is actually available here:** to be defined.
- **Condition changed for the second playthrough and effect on a bystander:** candidate, not decided: a different watch shift, which moves the humans and their bubbles; a bystander (crew member) reacts to diversions, puddles or the glue in the open.
- **Production-only settings, omissions, provisional values and discoveries for later review:** open points from the level design, non-blocking: (1) one young or several specimens in the slice; (2) outcome after the young is freed; (3) whether Pip moves or stays in its niches.

---

## 5. Playtest record

| Build and platform | Scenario ID and steps | Expected | Observed | Status | Evidence and next action |
| --- | --- | --- | --- | --- | --- |
| No build yet | — | — | — | Untested | First playable not started |

---

## 6. Repository

The dedicated public repository required for the contest is prepared but not yet created; see [`REPOSITORY.md`](REPOSITORY.md).

# Localization Native Review Tracker (`docs/L10N_REVIEW.md`)

**Languages:** English (`en`), हिन्दी (`hi`), मराठी (`mr`)  
**Source Tables:** `Assets/_Snan/Resources/Localization/{en,hi,mr}.json`  
**Total Keys:** `147` (`100%` key and `{0}/{1}` placeholder parity verified via **`Snan > Localization > Validate`** / `SnanLocalizationValidator`)  
**Text Backends:** `ITextRenderer` (`TmpTextRenderer` default; Gate-0 Fallback B `PrebakedTextRenderer` + `Tools/PrebakeText/prebake_strings.py`)

Per Master Project Document §11.1, all Hindi and Marathi strings—especially newly drafted UI/prompt strings beyond §11.2—must be reviewed by a fluent/native speaker (and ritual terms verified with a pandit/scholar) before public release.

---

## 1. Strings Seeded Verbatim from Master Doc §11.2 (43 keys)

These keys match the draft starter table in `Shahi-Snan-XR_Master-Project-Document.md` §11.2 and still carry the Master Doc's native-review requirement:
- `ui.title`, `ui.start`, `ui.click_to_begin`, `ui.settings`, `ui.language`, `ui.resume`, `ui.back`, `ui.quit`, `ui.controls`, `ui.credits`
- `ui.volume.master`, `ui.volume.music`, `ui.volume.ambient`, `ui.volume.voice`, `ui.volume.sfx`
- `ui.subtitles`, `ui.mantra.show`, `ui.quality`, `ui.comfort`, `ui.dips.choose`
- `step.arrival.title`, `step.arrival.instr`, `step.pranam.title`, `step.pranam.instr`, `step.sankalp.title`, `step.sankalp.instr`, `step.enter.title`, `step.enter.instr`, `step.sprinkle.title`, `step.sprinkle.instr`, `step.mantra.title`, `step.dips.title`, `step.dips.instr`, `step.arghya.title`, `step.arghya.instr`, `step.deepdaan.title`, `step.deepdaan.instr`, `step.exit.title`
- `prompt.interact`, `prompt.hold`
- `outro.title`, `outro.dips`, `legal.disclaimer`

---

## 2. Newly Drafted Keys (Phases 1–3 — Requires Native HI & MR Review)

| Key | English (`en`) | Hindi Draft (`hi`) | Marathi Draft (`mr`) | Notes / Review Status |
|---|---|---|---|---|
| `ui.pause` | Paused | विराम | विराम | Needs native review (UI naturalness) |
| `ui.click_to_resume` | Click to resume | फिर से शुरू करने के लिए क्लिक करें | पुढे सुरू ठेवण्यासाठी क्लिक करा | Needs native review |
| `ui.mobile_notice` | For the best experience, please open Amrit Snan on a desktop browser. | बेहतर अनुभव के लिए कृपया अमृत स्नान को डेस्कटॉप ब्राउज़र पर खोलें। | उत्तम अनुभवासाठी कृपया अमृत स्नान डेस्कटॉप ब्राउझरवर उघडा. | Needs native review |
| `ui.lang.en` | English | English | English | Autonym (intentional) |
| `ui.lang.hi` | हिन्दी | हिन्दी | हिन्दी | Autonym (intentional) |
| `ui.lang.mr` | मराठी | मराठी | मराठी | Autonym (intentional) |
| `ui.reset_defaults` | Reset to Defaults | डिफ़ॉल्ट पर रीसेट करें | मूळ सेटिंग्जवर परत आणा | Needs native review |
| `ui.text_backend.tmp` | Renderer: TextMeshPro | रेंडरर: TextMeshPro | रेंडरर: TextMeshPro | Dev/Gate-0 label |
| `ui.text_backend.prebaked` | Renderer: Prebaked Sprites | रेंडरर: प्रीबेक्ड स्प्राइट्स | रेंडरर: प्रीबेक्ड स्प्राइट्स | Dev/Gate-0 label |
| `prompt.pranam` | Press {0} for Pranam | प्रणाम के लिए {0} दबाएँ | प्रणामासाठी {0} दाबा | Needs native + ritual phrasing review |
| `prompt.sankalp` | Hold {0} for Sankalp | संकल्प के लिए {0} दबाए रखें | संकल्पासाठी {0} दाबून ठेवा | Needs native + ritual phrasing review |
| `prompt.touch_water` | Hold {0} to touch water to head | मस्तक पर जल लगाने हेतु {0} दबाए रखें | मस्तकाला पाणी लावण्यासाठी {0} दाबून ठेवा | Needs native + ritual phrasing review |
| `prompt.arghya` | Hold {0} to offer Surya Arghya | सूर्य अर्घ्य के लिए {0} दबाए रखें | सूर्य अर्घ्यासाठी {0} दाबून ठेवा | Needs native + ritual phrasing review |
| `prompt.deepdaan` | Press {0} to release diya | दीप प्रवाहित करने हेतु {0} दबाएँ | दिवा सोडण्यासाठी {0} दाबा | Needs native + ritual phrasing review |
| `prompt.sandbox_test` | Hold {0} to test Ritual Anchor | रिचुअल एंकर परीक्षण हेतु {0} दबाए रखें | रिच्युअल अँकर तपासण्यासाठी {0} दाबून ठेवा | Dev sandbox only |
| `sandbox.title` | Gate-0 Devanagari & Sandbox Test | गेट-0 देवनागरी एवं सैंडबॉक्स परीक्षण | गेट-० देवनागरी व सैंडबॉक्स चाचणी | Dev sandbox only |
| `sandbox.controls_hint` | WASD: Move \| Mouse/Tab: Look \| E: Hold Interact \| 1/2/3: EN/HI/MR \| 4: Toggle Renderer | WASD: चलें \| Mouse/Tab: देखें \| E: होल्ड इंटरैक्ट \| 1/2/3: EN/HI/MR \| 4: रेंडरर बदलें | WASD: चाला \| Mouse/Tab: पहा \| E: होल्ड इंटरअॅक्ट \| 1/2/3: EN/HI/MR \| 4: रेंडरर बदला | Dev sandbox only |
| `sandbox.gate0_title` | Devanagari Shaping Verification (TMP vs Prebaked) | देवनागरी शेपिंग जाँच (TMP बनाम प्रीबेक्ड) | देवनागरी शेपिंग तपासणी (TMP विरुद्ध प्रीबेक्ड) | Dev sandbox only |
| `sandbox.toggle_renderer` | Toggle Renderer (4) | रेंडरर बदलें (4) | रेंडरर बदला (4) | Dev sandbox only |
| `sandbox.interact_done` | Ritual Anchor interaction completed. | रिचुअल एंकर क्रिया पूर्ण हुई। | रिच्युअल अँकर कृती पूर्ण झाली. | Dev sandbox only |

---

## 3. Newly Drafted Keys (Phases 4–6 — Machine-Drafted HI & MR, Requires Native Review)

| Key | English (`en`) | Hindi Draft (`hi`) | Marathi Draft (`mr`) | Notes / Review Status |
|---|---|---|---|---|
| `ui.main_menu` | Main Menu | मुख्य मेनू | मुख्य मेनू | Needs native review |
| `ui.confirm` | Continue | आगे बढ़ें | पुढे जा | Needs native review |
| `ui.skip` | Skip | छोड़ें | वगळा | Needs native review |
| `ui.replay` | Replay | पुनः अनुभव करें | पुन्हा अनुभव घ्या | Needs native review |
| `ui.loading` | Loading... | लोड हो रहा है... | लोड होत आहे... | Needs native review |
| `ui.fullscreen` | Fullscreen | पूर्ण स्क्रीन | पूर्ण स्क्रीन | Needs native review |
| `ui.menu_open` | Menu (F1) | मेनू (F1) | मेनू (F1) | Needs native review |
| `ui.dips.3` | 3 Dips | 3 डुबकियाँ | ३ डुबक्या | Needs native review |
| `ui.dips.5` | 5 Dips | 5 डुबकियाँ | ५ डुबक्या | Needs native review |
| `ui.dips.7` | 7 Dips | 7 डुबकियाँ | ७ डुबक्या | Needs native review |
| `ui.dips.counter` | {0} / {1} | {0} / {1} | {0} / {1} | Numeric format |
| `ui.tab.audio` | Audio | ध्वनि | ध्वनी | Needs native review |
| `ui.tab.language` | Language | भाषा | भाषा | Needs native review |
| `ui.tab.graphics` | Graphics | ग्राफ़िक्स | ग्राफिक्स | Needs native review |
| `ui.tab.controls` | Controls | नियंत्रण | नियंत्रणे | Needs native review |
| `ui.tab.comfort` | Comfort / VR | आराम / VR | सुखद अनुभव / VR | Needs native review |
| `ui.tab.accessibility` | Accessibility | सुगम्यता | सुलभता | Needs native review |
| `ui.mute_unfocused` | Mute when unfocused | फ़ोकस हटने पर मूक करें | फोकस नसताना आवाज बंद | Needs native review |
| `ui.subtitles.size` | Subtitle size | उपशीर्षक आकार | उपशीर्षक आकार | Needs native review |
| `ui.size.small` | Small | छोटा | लहान | Needs native review |
| `ui.size.medium` | Medium | मध्यम | मध्यम | Needs native review |
| `ui.size.large` | Large | बड़ा | मोठा | Needs native review |
| `ui.mantra.devanagari` | Show Devanagari | देवनागरी दिखाएँ | देवनागरी दाखवा | Needs native review |
| `ui.mantra.translit` | Show transliteration | लिप्यंतरण दिखाएँ | लिप्यंतरण दाखवा | Needs native review |
| `ui.mantra.meaning` | Show meaning | अर्थ दिखाएँ | अर्थ दाखवा | Needs native review |
| `ui.quality.low` | Low | निम्न | कमी | Needs native review |
| `ui.quality.medium` | Medium | मध्यम | मध्यम | Needs native review |
| `ui.quality.high` | High | उच्च | उच्च | Needs native review |
| `ui.render_scale` | Render scale | रेंडर स्केल | रेंडर स्केल | Needs native review |
| `ui.fov` | Field of view | दृष्टि क्षेत्र (FOV) | दृष्टी क्षेत्र (FOV) | Needs native review |
| `ui.show_fps` | Show FPS | FPS दिखाएँ | FPS दाखवा | Needs native review |
| `ui.sensitivity` | Look sensitivity | दृष्टि संवेदनशीलता | दृष्टी संवेदनशीलता | Needs native review |
| `ui.invert_y` | Invert Y axis | Y अक्ष उल्टा करें | Y अक्ष उलटा करा | Needs native review |
| `ui.rumble` | Gamepad rumble | गेमपैड कंपन | गेमपॅड कंपन | Needs native review |
| `ui.head_bob` | Head bob | सिर की हल्की गति | चालताना डोक्याची हालचाल | Needs native review |
| `ui.reduce_motion` | Reduce motion | गति कम करें | हालचाल कमी करा | Needs native review |
| `ui.turn_style` | VR snap turn | VR स्नैप मोड़ | VR स्नॅप वळण | Clarified toggle label; needs native review |
| `ui.locomotion` | VR teleport locomotion | VR टेलीपोर्ट चालन | VR टेलिपोर्ट हालचाल | Clarified toggle label; needs native review |
| `ui.move_vignette` | Move vignette | गति विग्नेट | हालचाल विग्नेट | Needs native review |
| `ui.dominant_hand` | Left-handed (VR) | बायाँ प्रमुख हाथ (VR) | डावा प्रमुख हात (VR) | Clarified toggle label; needs native review |
| `ui.seated_mode` | Seated mode | बैठकर मोड | बसलेला मोड | Needs native review |
| `ui.haptics_intensity` | Haptics intensity | हैप्टिक्स तीव्रता | हॅप्टिक्स तीव्रता | Needs native review |
| `ui.dips.default` | Default dips | डिफ़ॉल्ट डुबकियाँ | मूळ डुबक्या | Needs native review |
| `step.mantra.instr` | Listen to and reflect upon the sacred snan mantra. | पवित्र स्नान मंत्र का श्रवण एवं मनन करें। | पवित्र स्नान मंत्र ऐका आणि मनन करा. | Needs native + ritual phrasing review |
| `step.exit.instr` | Walk calmly back up the steps to the ghat. | सीढ़ियों से शांत भाव से घाट पर वापस आएँ। | पायऱ्या चढून शांतपणे घाटावर परत या. | Needs native + ritual phrasing review |
| `prompt.dip` | Press {0} to dip | डुबकी लगाने के लिए {0} दबाएँ | डुबकी मारण्यासाठी {0} दाबा | Needs native review |
| `prompt.dip_too_shallow` | Step deeper into the water to dip. | डुबकी लगाने के लिए गहरे जल में जाएँ। | डुबकी मारण्यासाठी अधिक खोल पाण्यात जा. | Needs native review |
| `mantra.snan.meaning` | O Ganga, Yamuna, Godavari, Saraswati, Narmada, Sindhu and Kaveri — be present in this water. | हे गंगा, यमुना, गोदावरी, सरस्वती, नर्मदा, सिंधु और कावेरी — इस जल में सान्निध्य प्रदान करें। | हे गंगा, यमुना, गोदावरी, सरस्वती, नर्मदा, सिंधू आणि कावेरी — या जलात सान्निध्य द्या. | Provisional mantra translation (scholar review needed) |
| `mantra.play` | Recite | उच्चारण सुनें | मंत्र ऐका | Needs native review |
| `controls.scheme.kbm` | Keyboard & Mouse | कीबोर्ड और माउस | कीबोर्ड आणि माउस | Needs native review |
| `controls.scheme.gamepad` | Gamepad | गेमपैड | गेमपॅड | Needs native review |
| `controls.scheme.xr` | Quest 2 Controller | क्वेस्ट 2 नियंत्रक | क्वेस्ट २ नियंत्रक | Needs native review |
| `controls.body.kbm` | Move: W A S D ... | चलें: W A S D ... | चाला: W A S D ... | Needs native review |
| `controls.body.gamepad` | Move: Left Stick ... | चलें: बायाँ स्टिक ... | चाला: डावी स्टिक ... | Needs native review |
| `controls.body.xr` | Move: Left Thumbstick ... | चलें: बायाँ थंबस्टिक ... | चाला: डावी थंबस्टिक ... | Needs native review |
| `outro.card1.title` | Ramkund, Panchavati | रामकुंड, पंचवटी | रामकुंड, पंचवटी | Cultural card; needs native review |
| `outro.card1.body` | Associated with Lord Rama's exile... | पंचवटी में भगवान राम... | पंचवटीतील प्रभू श्रीरामांच्या... | Cultural card; needs native review |
| `outro.card2.title` | Akhara Peshwai | अखाड़ा पेशवाई | आखाडा पेशवाई | Cultural card; needs native review |
| `outro.card2.body` | During Amrit Snan, Vaishnava akharas... | अमृत स्नान के समय... | अमृत स्नानाच्या वेळी... | Cultural card; needs native review |
| `outro.card3.title` | Godavari — Dakshin Ganga | गोदावरी — दक्षिण गंगा | गोदावरी — दक्षिण गंगा | Cultural card; needs native review |
| `outro.card3.body` | Originating at Trimbakeshwar... | त्र्यंबकेश्वर से उद्गमित... | त्र्यंबकेश्वर येथून उगम... | Cultural card; needs native review |
| `outro.prev` | Prev | पिछला | मागील | Needs native review |
| `outro.next` | Next | अगला | पुढील | Needs native review |
| `vo.river_welcome` | Listen to the dawn flow of the sacred Godavari. | भोर के समय पवित्र गोदावरी की धारा को सुनें। | पहाटेच्या वेळी पवित्र गोदावरीचा प्रवाह ऐका. | Needs native review |

---

## 4. Newly Drafted Keys (Phases 7–8 — Machine-Drafted HI & MR, Requires Native Review)

| Key | English (`en`) | Hindi Draft (`hi`) | Marathi Draft (`mr`) | Notes / Review Status |
|---|---|---|---|---|
| `ui.mantra_open` | Mantra (M) | मंत्र (M) | मंत्र (M) | Needs native review |
| `ui.mode.flat` | Flat Mode (WASD + Mouse) | फ़्लैट मोड (WASD + माउस) | फ्लॅट मोड (WASD + माउस) | Needs native review |
| `ui.mode.vr` | VR Mode (6DoF XR) | VR मोड (6DoF XR) | VR मोड (6DoF XR) | Needs native review |
| `ui.mode.flat_active` | Active: Flat Mode (WASD + Mouse) | सक्रिय: फ़्लैट मोड (WASD + माउस) | सक्रिय: फ्लॅट मोड (WASD + माउस) | Needs native review |
| `ui.mode.vr_active` | Active: VR Mode (6DoF XR Ready) | सक्रिय: VR मोड (6DoF XR तैयार) | सक्रिय: VR मोड (6DoF XR तयार) | Needs native review |
| `ui.mode.vr_unavailable` | No XR headset/runtime detected (or running in WebGL). Please use Flat Mode or connect a headset. | कोई XR हेडसेट/रनटाइम नहीं मिला... | कोणताही XR हेडसेट/रनटाइम आढळला नाही... | Needs native review |
| `mantra.music_play` | Mantra Music: Play | मंत्र संगीत: चलाएँ | मंत्र संगीत: सुरू करा | Needs native review |
| `mantra.music_pause` | Mantra Music: Pause | मंत्र संगीत: रोकें | मंत्र संगीत: थांबवा | Needs native review |
| `prompt.arghya_face_east` | Face East toward the rising sun for Surya Arghya. | सूर्य अर्घ्य के लिए पूर्व में उगते सूर्य की ओर मुख करें। | सूर्य अर्घ्यासाठी पूर्वेकडे उगत्या सूर्याकडे तोंड करा. | Needs native review |
| `vo.arrival` | Dawn breaks over Ramkund on the sacred Godavari. Walk toward the ghat steps. | पवित्र गोदावरी के रामकुंड पर भोर हो रही है।... | पवित्र गोदावरीच्या रामकुंडावर पहाट होत आहे.... | Needs native + narration review |
| `vo.pranam` | Bow respectfully to Mother Godavari before stepping into the river. | नदी में प्रवेश से पहले माँ गोदावरी को श्रद्धापूर्वक प्रणाम करें। | नदीत प्रवेश करण्यापूर्वी आई गोदावरीला भक्तिभावाने प्रणाम करा. | Needs native + narration review |
| `vo.sankalp` | Hold your sacred resolve in stillness before bathing. | स्नान से पूर्व शांत मन से पवित्र संकल्प धारण करें। | स्नानापूर्वी शांत मनाने पवित्र संकल्प करा. | Needs native + narration review |
| `vo.enter` | Descend the stone steps slowly into the cool waters of the Godavari. | पत्थर की सीढ़ियों से धीरे-धीरे गोदावरी के शीतल जल में उतरें। | दगडी पायऱ्यांवरून हळूहळू गोदावरीच्या शीतल पाण्यात उतरा. | Needs native + narration review |
| `vo.sprinkle` | Touch the sacred water to your head in reverence. | श्रद्धा से पवित्र जल को अपने मस्तक से लगाएँ। | भक्तिभावाने पवित्र पाणी मस्तकाला लावा. | Needs native + narration review |
| `vo.mantra` | Listen to the Snan mantra invoking India's seven sacred rivers. | भारत की सात पवित्र नदियों का आह्वान करने वाले स्नान मंत्र को सुनें। | भारतातील सात पवित्र नद्यांचे आवाहन करणारा स्नान मंत्र ऐका. | Needs native + narration review |
| `vo.dips` | Take your sacred dips in the Godavari. | गोदावरी में अपनी पवित्र डुबकियाँ लगाएँ। | गोदावरीत तुमच्या पवित्र डुबक्या घ्या. | Needs native + narration review |
| `vo.dips_complete` | Har Har Gange! Your sacred dips are complete. | हर हर गंगे! आपकी पवित्र डुबकियाँ पूर्ण हुईं। | हर हर गंगे! तुमच्या पवित्र डुबक्या पूर्ण झाल्या. | Needs native + narration review |
| `vo.arghya` | Om Suryaya Namah — offer water toward the rising eastern sun. | ॐ सूर्याय नमः — उगते हुए पूर्व के सूर्य को जल अर्पित करें। | ॐ सूर्याय नमः — उगत्या पूर्वेकडील सूर्याला जल अर्पण करा. | Needs native + narration review |
| `vo.deepdaan` | Offer a lit diya upon the flowing river, or press Space to continue. | प्रवाहित नदी पर दीप अर्पित करें, या आगे बढ़ने के लिए Space दबाएँ। | वाहत्या नदीवर दिवा अर्पण करा, किंवा पुढे जाण्यासाठी Space दाबा. | Needs native + narration review |
| `vo.exit` | Ascend the ghat steps calmly as morning light fills Panchavati. | पंचवटी में प्रभात का प्रकाश फैलते ही शांत भाव से घाट की सीढ़ियाँ चढ़ें। | पंचवटीत सकाळचा प्रकाश पसरत असताना शांतपणे घाटाच्या पायऱ्या चढा. | Needs native + narration review |

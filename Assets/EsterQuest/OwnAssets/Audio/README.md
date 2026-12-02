# EsterQuest audio

The music and non-journal effects were synthesized locally for this game. Regenerate those effects with `node tools/audio/generate-esterquest-sfx.cjs` from the repository root. The music source is `tools/audio/generate-quiet-lab-study.cjs`.

The user supplied the 13 `Effects/Journal/BookFlip*.wav` recordings from [Voltiment555's Book Flip Sounds on OpenGameArt](https://opengameart.org/content/book-flip-sounds), whose publisher page labels the pack CC0. The selected files were validated as 44.1 kHz, stereo, 16-bit PCM WAV with no clipped samples, and the Journal folder passed a Windows Defender scan on 23 November 2026. The local file hashes are in `tools/audio/owned-audio-verification.txt`. The publisher page does not provide checksums, so the exact files cannot be independently matched to the posted ZIP.

Page turns choose among BookFlip1, BookFlip3, and BookFlip4 without an immediate repeat. Opening uses BookFlip8; closing uses BookFlip11. Their individual playback gains are 0.22, 0.12, 0.35, 0.20, and 0.18, respectively, before the 55% effects-volume control. The earlier synthesized `JournalPageTurn.wav`, `JournalOpen.wav`, and `JournalClose.wav` remain as inactive drafts and are not assigned in Bootstrap. The [user's page-turn video](https://www.youtube.com/watch?v=-9lky-djA7w) and [Freesound book recording](https://freesound.org/people/exterminat/sounds/164806/) remain references only.

`Music/QuietLabStudy.wav` is the quiet 64-second loop used continuously through all six rooms. It starts enabled each session at 12% source volume; the Sound panel can mute it or change its level. Effects use a separate 55% default control and lower per-cue gains. No dialogue cue exists.

| File in `Effects/` | In-game use |
| --- | --- |
| `UiClick.wav` | Sound panel buttons |
| `Interaction.wav` | Accepted physical sample or model selection and dropper charging |
| `GentleSuccess.wav` | Correct analyzer result and successful inspection |
| `GentleIncorrect.wav` | Incorrect analyzer result and unsuccessful inspection |
| `GentleLevelClear.wav` | Level clear event; replaces a pending success cue |
| `FootstepTile01.wav` | First tile footstep variation |
| `FootstepTile02.wav` | Second tile footstep variation |
| `FootstepTile03.wav` | Third tile footstep variation |
| `FootstepTile04.wav` | Fourth tile footstep variation |
| `Journal/BookFlip1.wav`, `Journal/BookFlip3.wav`, `Journal/BookFlip4.wav` | Randomized journal page turns and section changes |
| `Journal/BookFlip8.wav` | Opening the journal cover |
| `Journal/BookFlip11.wav` | Closing the journal cover |
| `SoftObjectPush.wav` | Soft caster roll and wheel ticks while pushing a puzzle cart |
| `IngredientDrop.wav` | Accepted reagent and catalyst drops |
| `LiquidPour.wav` | Accepted liquid pours and water addition |
| `LeverSwitch.wav` | Accepted purification and aspirin control changes |
| `EsterificationModel.wav` | Room 3 ester model transformation |
| `ReactionBathWarm.wav` | Reaction setup warm-bath run |
| `PurificationConveyor.wav` | Room 5 conveyor animation or partial route |
| `PurificationStreams.wav` | Room 5 close-up stream animation |
| `AspirinBathWarm.wav` | Room 6 synthesis warm-bath run |
| `AspirinConveyor.wav` | Room 6 conveyor run |
| `HandoffStarter.wav` | Starter to preparation belt |
| `HandoffCharge.wav` | Prepared charge to synthesis belt |
| `HandoffReaction.wav` | Reaction to isolation belt |
| `HandoffJar.wav` | Jar to polishing belt |
| `HandoffDiagnostic.wav` | Diagnostic to mentor belt |
| `HandoffPolished.wav` | Polished sample to mentor belt |

Run `node --test tools/audio/test-generated-sfx.cjs tools/audio/test-bookflip-assets.cjs tools/audio/test-audio-wiring.cjs` to check the generated files, recorded WAVs, and Bootstrap wiring. The source and sound manifest is in `tools/audio/owned-audio-verification.txt`.

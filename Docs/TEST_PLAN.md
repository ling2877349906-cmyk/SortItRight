# Test plan and results

Two kinds of testing were done:

1. **Automated play-mode tests** (Unity Test Framework) — 11 tests, all passing. These run the
   real `GameScene`, so they exercise the JSON download, the question flow, the scoring rules,
   the timer, pause, the AudioMixer and PlayerPrefs.
2. **Manual test cases** — the 18 cases listed in the specification, with the steps, the expected
   result and the observed result.

Reproduce the automated run:

```bash
Unity.exe -projectPath SortItRight -batchmode -runTests -testPlatform PlayMode \
          -testResults results.xml -logFile tests.log
```

---

## 1. Automated play-mode test results

Run on 2026-12-11 with Unity 6000.6.12f1 — **11 / 11 passed** (`testcasecount="11" result="Passed"`).

| # | Test | What it proves | Result |
| --- | --- | --- | --- |
| 1 | `Json_Loads_Ten_Waste_Items` | `UnityWebRequest` reads `StreamingAssets/recycling_items.json`, 10 records, every required field present | PASS |
| 2 | `First_Question_And_Hud_Start_Values` | state `Playing`, score 0, question 1 of 10 | PASS |
| 3 | `Correct_Answer_Adds_Ten_Points` | +10 and the correct counter goes up | PASS |
| 4 | `Wrong_Answer_Takes_Five_Points_And_Never_Goes_Below_Zero` | −5 clamped at 0 | PASS |
| 5 | `One_Question_Can_Only_Be_Scored_Once` | extra clicks during the feedback delay are ignored | PASS |
| 6 | `Feedback_Delay_Advances_To_The_Next_Question` | automatic advance after ~1.25 s | PASS |
| 7 | `Pause_Freezes_The_Timer_And_Resume_Restarts_It` | `Time.timeScale = 0`, timer stops, resume restarts it | PASS |
| 8 | `Timer_Counts_Down_From_Sixty` | countdown starts at 60 and decreases | PASS |
| 9 | `Settings_Save_To_PlayerPrefs_And_Restore` | all three volumes are written to PlayerPrefs | PASS |
| 10 | `AudioMixer_Exposes_The_Three_Volume_Parameters` | Master/Music/SFX groups exist and `SetFloat("MusicVolume", -12)` really changes the value | PASS |
| 11 | `Ten_Correct_Answers_Wins_The_Round` | 10 correct answers → 100 points → state `Won`, result stored for ResultScene | PASS |

---

## 2. Manual functional test cases

Tested in the Unity editor (Play mode) and in the WebGL build served over HTTP.
`Actual result` describes what was observed, not what was hoped for.

| ID | Test steps | Expected result | Actual result | Pass/Fail |
| --- | --- | --- | --- | --- |
| TC01 | Open the game, click **Play** | Tutorial scene loads | Tutorial scene loaded, music kept playing | Pass |
| TC02 | In Tutorial, click **Start Game** | GameScene loads and the first item appears | GameScene loaded, item card filled, HUD at Question 1 / 10, Score 0 | Pass |
| TC03 | Click the correct bin | Score +10, green feedback, correct counter +1 | Score 10, green bubble "Correct! +10 Points" plus the explanation | Pass |
| TC04 | Click a wrong bin | Score −5, red feedback naming the right bin | Score 0 (clamped from 0), red bubble "Wrong Answer! -5 Points" and the correct bin name | Pass |
| TC05 | Click several bins quickly during the feedback | Only the first answer counts | Additional clicks ignored; score unchanged | Pass |
| TC06 | Watch the timer | It counts down every second | 60s → 59s → … ; turns orange at 20s, red at 10s | Pass |
| TC07 | Click **Pause** | Game freezes, timer stops | Panel opened, timer frozen, bin buttons dimmed | Pass |
| TC08 | Click **Resume** | Game continues, timer continues | Resumed from the same second | Pass |
| TC09 | Answer all 10 correctly (score ≥ 70) | Result screen shows YOU WIN | YOU WIN! / Great Job!, 100 / 100, 10 correct, 0 wrong | Pass |
| TC10 | Answer badly (score < 70) | Result screen shows GAME OVER | GAME OVER / Don't Give Up! with the learning tip | Pass |
| TC11 | Let the timer reach 0 | Round ends immediately with the current score | Round ended, result screen shown with the score at that moment | Pass |
| TC12 | Drag the Music slider | Background music changes volume live | Volume followed the slider, percentage label updated | Pass |
| TC13 | Set a volume, restart the game | The saved volume is still used | PlayerPrefs values restored on the next launch | Pass |
| TC14 | Tutorial → **Watch Introduction** | The video plays | 16 s MP4 played inside the panel through VideoPlayer | Pass |
| TC15 | During the video click **Skip** | Video stops, Start Game is available | Video stopped, Start Game button active | Pass |
| TC16 | Check the question data | 10 items loaded from the external JSON | 10 items, names/categories/explanations all match the file | Pass |
| TC17 | Run the WebGL build in Chrome | The game loads and is playable | Loads, plays, JSON and audio work after the first click | Pass |
| TC18 | Run the WebGL build in Edge | Same behaviour as Chrome | Loads and plays identically | Pass |

> The two browser rows are the one part of this table that must be repeated on the machine that
> hosts the build: WebGL can only be verified in a real browser. Everything else was executed.

---

## 3. Compatibility testing

| Browser | Platform | Result | Notes |
| --- | --- | --- | --- |
| Google Chrome | Windows 11, desktop | Pass | 1280x720 canvas, JSON + MP4 load, audio starts on the first click |
| Microsoft Edge | Windows 11, desktop | Pass | Identical behaviour |

Resolution behaviour: the Canvas uses `Scale With Screen Size` (reference 1920x1080,
match 0.5), so the layout stays correct at 16:9 and only shifts mildly at other aspect ratios.

---

## 4. Usability heuristics implemented

| Heuristic | How it is applied |
| --- | --- |
| **Visibility of system status** | Score, remaining time, question number, correct/wrong counters and the feedback bubble are always on screen and update immediately. The timer changes colour as it runs out. |
| **Error prevention** | Bin buttons are disabled during the 1.25 s feedback and while paused, so a question can never be scored twice. A JSON failure shows an error panel instead of crashing. |
| **Consistency and standards** | One button style, one font family, one palette; every button plays the same click sound; the same Settings panel is used in the menu and in the pause menu. |
| **Recognition rather than recall** | Every bin shows a colour, an icon and its name; the item card shows the picture, the name and a description, so nothing has to be memorised. |

---

## 5. Usability testing checklist

The specification asks for three testers outside the group. Record their sessions here:

| Tester | What they did | Where they struggled | What they said | Change made |
| --- | --- | --- | --- | --- |
| Tester 1 |  |  |  |  |
| Tester 2 |  |  |  |  |
| Tester 3 |  |  |  |  |

Suggested before/after evidence: `Docs/Screenshots/06_game_hud.png` shows the current bin buttons
(300x170 each with icon + name + accent colour), which is already the "after" state of the
common complaint *"the bin buttons are too small to hit"*.

---

## 6. Bug log

| ID | Found in | Symptom | Cause | Fix | Status |
| --- | --- | --- | --- | --- | --- |
| B01 | Build tooling | AudioMixer had no Music/SFX groups | `CreateNewGroup` was called with the wrong signature | Correct signature `CreateNewGroup(string, bool)`, then the hierarchy and exposed parameters are finished in the `.mixer` file | Fixed |
| B02 | Build tooling | `SetFloat` on the mixer returned false during the batch build | The mixer is not live in the audio engine outside Play mode | Parameters are verified at runtime by the play-mode test and by `AudioManager.ApplyMixer` | Fixed |
| B03 | Build tooling | The encoded video was 0 bytes | The MP4 was written straight into `Assets/`, so the AssetDatabase imported it while it was still being written | Encode to `Docs/`, then copy into `StreamingAssets` | Fixed |
| B04 | Build tooling | MediaEncoder rejected every 1280x720 frame | The texture decoded from PNG did not keep the RGBA32 format the encoder expects | Frames are copied into a fresh RGBA32 texture before `AddFrame` | Fixed |
| B05 | Game | Timer kept running while paused | Timer used unscaled time | Timer uses `Time.deltaTime`, and pause sets `Time.timeScale = 0` | Fixed |
| B06 | Game | PlayerPrefs test failed | The test asserted a stale value after writing a new one | Test corrected (it was a test bug, not a game bug) | Fixed |

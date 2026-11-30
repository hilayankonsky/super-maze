# Milestone 5 performance report

## 1. Device and test

Samsung SM-S906E running an Android Development Build made with Unity `6000.6.7f1`. Measurements were recorded in Unity Profiler with Deep Profile off. Before and after runs used the same scenario: lose a level, then tap **Home** on the loss screen.

## 2. Problem, cause and fix

Returning to `Home` caused a brief hitch because `GoHome()` used the synchronous `SceneManager.LoadScene("Home")` call. It now uses `LoadSceneAsync("Home", LoadSceneMode.Single)` so loading can span several frames. A shared navigation guard prevents repeated button presses from starting a second transition. [LevelGameManager.cs](SuperMaze/Assets/Scripts/Game/LevelGameManager.cs)

## 3. Before / After

| Metric | Before (frame 126) | After 03 (frame 101) |
| --- | ---: | ---: |
| CPU frame time | 77.57 ms | 54.88 ms |
| GC Alloc — PlayerLoop | 112,844 B | 109,904 B |
| Texture Memory | 70.07 MiB | 82.64 MiB |

Peak CPU frame time fell by about **29.3%**. After 03 had the highest peak of the three after runs. The other two peaked at **34.34 ms** and **52.19 ms**. Texture Memory is the alternative metric to Batches.

**Limitations** — The after runs measured the loading fix before the Android texture changes and the explicit FPS target. Texture memory rose at scene activation. In the first after run, the time from the load request to the start of scene integration rose from **89.03 ms** to **265.28 ms**. The total time until `Home` was displayed was not measured.

## 4. Two Profiler screenshots

**Before — frame 126 (77.57 ms)**

![Before the loading fix, frame 126](media/performance/before-frame-126.png)

**After 03 — frame 101 (54.88 ms)**

![After the loading fix, frame 101](media/performance/after-03-frame-101.png)

## 5. Android textures

All three textures use Android overrides.

| Texture | Max Size | ASTC format | Mipmaps |
| --- | ---: | --- | --- |
| BrokenHeart | 512 | ASTC 4×4 | Off |
| Star | 256 | ASTC 4×4 | Off |
| FloorStartJoined | 2048 | ASTC 6×6 | Off |

## 6. Frame rate

`Bootstrap.Awake()` explicitly sets `Application.targetFrameRate = 30`. [DECISIONS.md](DECISIONS.md)

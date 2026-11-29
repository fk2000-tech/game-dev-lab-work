CSC495 Lab 09 - Intelligent Enemy AI (asset package)
====================================================
1. Install: Window > Package Manager > Unity Registry > AI Navigation.
2. Project Settings > Player > Other Settings > Active Input Handling = Both.
3. Import Mixamo FBX files (optional, can be done later):
     Assets/Models/Player : character (with skin) + Idle / Walking / Running (without skin)
     Assets/Models/Enemy  : a DIFFERENT character + Idle / Walking / Running
   Keep "Idle", "Walk", "Run" in the animation file names.
4. Menu: CSC495 > Build Indoor AI Level (Hospital Wing)
   (re-run it after importing Mixamo files to swap the placeholder capsules for the characters).
5. Select Environment, check the NavMesh is blue in all 4 rooms (click Bake if not), Ctrl+S, press Play.
Controls: WASD/arrows, Left Shift = run.
Enemy: patrols WP_01..WP_04, chases inside 6 m, returns to patrol beyond 9 m.

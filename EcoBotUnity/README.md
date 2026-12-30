# EcoBot — Save the Park

Open this folder in Unity Hub with 6000.3.27f1. Open **Assets/Save the Park.unity** and press Play. The scene already contains the converted Blender geometry. Use the built-in render pipeline and legacy Input Manager.

Choose Start game, How to play or Quit on the opening screen. Click a button or use Up and Down, then Enter. Esc returns from the guide. The timer starts only when you begin playing. Select Main Menu from pause or results to reset the mission. Move with WASD, turn with the mouse and hold Shift to sprint. Press E or left click once within 2.7 metres to pick up an item or unload. Esc pauses and R restarts.

Sort 20 items within 180 seconds. Start with any category, collect all of it, then unload at its matching large bin before switching. Plastic is blue and includes the shop's polythene packets. Glass is green and cardboard is orange. Each delivered item earns 5 points. Trying to collect a different category costs 5 points and leaves that item in place. The maximum score is 100.

The bottom-left map shows litter as dots, bins as squares and your heading in white. A white outline marks the next matching pickup or the bin when the load is ready. The mission ends successfully only after the last unload.

Build for Windows x64 from File > Build Profiles. Keep the executable together with the data folder and libraries. The bundled build can run a headless logic check with -batchmode -nographics -ecoCheck.

Mission.cs contains the game loop, movement, pickup checks and HUD. SavePark.cs exposes scene references. Editor/MakePark.cs is the original scene conversion and build utility. The scene is already baked. Running Create again replaces generated assets.

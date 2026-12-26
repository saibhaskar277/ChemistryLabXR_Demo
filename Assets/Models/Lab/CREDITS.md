# Lab environment asset credits

All third-party models used for the lab environment are CC0 (public domain).
No attribution is required; this file records the sources for maintenance.

## Low-poly lab pack (CC0 1.0 Universal)

- Source: 3dassets.dev — "Science Laboratory and Cleanroom" low-poly pack
- Converted and material-mapped for URP by the build pipeline in this repository.
- Assets in `Assets/Models/Lab/Props/`:
  `Analytical_Balance`, `Beaker_Set`, `Bench_Corner_Module`, `Bench_Run_Drawer_Module`,
  `Bench_Run_Module`, `Centrifuge`, `Chemical_Store_Cabinet`,
  `Drying_Oven`, `Eyewash_Station`, `Flask_Set`, `Fume_Cupboard`, `Gas_Tap_Service_Spine`,
  `Hot_Plate_Stirrer`, `Interlocked_Door_Pair`, `Lab_Floor_Tile`, `Lab_Stool`,
  `Lab_Stool_Tall`, `Lab_Wall_Module`, `Lab_Wall_Module_Blue`, `Liquid_Nitrogen_Dewar`,
  `Measuring_Cylinder_Set`, `Petri_Dish_Stack`, `Ph_Meter`, `Pipette_Stand`,
  `Reagent_Shelf_Over_Bench`, `Rotary_Evaporator`, `Safety_Shower`, `Sample_Vial_Rack`,
  `Sharps_Bin`, `Solvent_Bottle_Shelf`, `Spectrophotometer`, `Test_Tube_Rack`,
  `Tip_Box_Stack`, `Upright_Microscope`, `Vortex_Mixer`, `Wash_Up_Sink_Unit`,
  `Waste_Bin_Set`, `Water_Bath`, `Whiteboard`.

## Textured chemistry props (CC0)

- Source: grab3d — free CC0 chemistry models (1024 px PBR BaseColor / Normal textures).
- Assets in `Assets/Models/Lab/Props/`:
  `Beaker`, `Bunsen_Burner`, `Burette`, `Erlenmeyer_Flask`, `Graduated_Cylinder`,
  `Lab_Funnel`, `Petri_Dish`, `Pipette`, `Retort_Stand`, `Round_Bottom_Flask`,
  `Safety_Goggles`.

## Custom assets (generated in-house, CC0)

- `Workbench_Top` and `Workbench_Guard` were generated procedurally with Blender
  (smooth bevelled slab, glass splash guards, steel rails) to fit the existing
  `table` collider footprint (3.0 m x 2.0 m, top surface at y = 0.92 m).

## Atoms and molecules

- `Assets/Models/GameReady/` contains procedurally generated Blender FBX
  ball-and-stick models (4 atoms, 7 molecules) built in-house. They share five
  URP Lit materials in `Assets/Models/GameReady/ProceduralMaterials/`
  (`M_Mol_H`, `M_Mol_C`, `M_Mol_N`, `M_Mol_O`, `M_Mol_Bond`).

# Verified campus map setup

The campus overview intentionally has no geography until a verified, top-down HELP University Subang 2 campus map is supplied. The existing Floor 1 walkway map is not a campus map.

1. Place a real, appropriately licensed, high-resolution map at `Assets/Resources/Campus/VerifiedCampusMap.png`. The image will be imported at up to 8192 pixels on its longest side; detail cannot exceed that of the supplied image. Large textures consume Quest memory: test the actual device and use a smaller image if necessary.
2. Edit `Assets/Resources/Campus/CampusMapMarkers.json`. Only enable a marker after identifying its actual position on that exact image: set `placed` to `true`, with `x` and `y` between 0 and 1. (0,0) is the top-left of the image; (1,1) is bottom-right. For example, x=0.5 and y=0.5 would be the image centre, not a statement about any real campus location.
3. Set an optional `locationId` only to an existing tour ID from `CampusCatalog.json`. The Block F entry uses `blockId: F` to open its existing floor/tour selection. Missing tours have no start button.
4. In Play mode, open Map, then Campus map. Test markers at the edges, panning, zooming, Reset, X, the B menu button, controller rays and tour navigation in the headset.

Left stick zoom and right stick pan apply only while the expanded map and menu are open. The existing walkway position map is separate.

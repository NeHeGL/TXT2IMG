namespace TXT2IMG;

/// <summary>
/// Per-style wording for the Klein engine. It follows plain sentences, so a style is one
/// descriptive clause after the subject: "{your prompt}. {style text}." The paper-craft styles are
/// artwork-first ("A kirigami paper artwork made entirely of ... The artwork depicts {your prompt}.") because
/// these models otherwise photograph a paper object instead of making the whole picture out of paper.
/// Klein ignores negative prompts, so each text states what to avoid. SDXL uses the same text plus an optional short
/// per-style negative prompt (<see cref="BuildNegative"/>); keep those short, long colour lists backfire (measured).
/// </summary>
public static class EngineStyles
{
    private static readonly Dictionary<string, (string Text, bool ArtworkFirst)> Klein = new()
    {
        ["3D Render"] = ("3D animated movie frame, stylized CGI, rounded shapes, simplified smooth surfaces, vibrant saturated colors, cartoon proportions, clearly not photorealistic, no text, no letters, no signature, no watermark", false),
        ["Anime"] = ("Japanese anime style, 2D anime illustration, manga art, clean thin dark outlines, flat cel shading, big expressive anime eyes on people and animals only (objects, buildings, boats and food never have eyes or faces), painted anime sky and clouds, studio anime still, drawn not photographic, no text, no letters, no signature, no watermark", false),
        ["Art Nouveau"] = ("Art Nouveau decorative illustration, sinuous flowing whiplash curves, graceful plant stems, flowers and leaves, an ornate floral decorative border framing the picture, bold dark outlines with flat muted colors, elegant ornamental design, the subject drawn exactly as requested, not a photo, no text, no letters, no signature, no watermark", false),
        ["Batik"] = ("A flat batik artwork seen straight on, the entire picture from edge to edge is made only of wax-resist dyed cotton cloth, bold flowing outlines, fine crackle lines from the wax and rich layered dye colors, the main subject, the ground, the sky and every object in the background are all made of it, simplified bold shapes with no smooth painted areas, no fine detail, no photographic detail, nothing photographed, no text, no letters, no signature, no watermark.", true),
        ["Bioluminescent Botanical Surrealism"] = ("Surreal glowing garden, bioluminescent leaves, unusual color palette, delicate organic detail", false),
        ["Blueprint"] = ("A blueprint technical drawing artwork made entirely of thin white lines on deep blue paper, with a fine grid and measurement ticks, every object drawn only as a white outline, nothing filled with color or texture, nothing photographed, no readable text.", true),
        ["Cartoon"] = ("classic hand-painted 2D animated feature film style, smooth flowing ink lines, one expressive charming main subject only with no other characters, simple painted background that matches the subject, warm saturated colors, hand-drawn cel animation, not realistic, no text, no letters, no signature, no watermark", false),
        ["Cave Painting"] = ("A flat cave painting artwork seen straight on, painted on a pale sandy cream and beige limestone cave wall with warm tan tones and a rough stone texture, one single large primitive painting that shows the whole subject exactly as requested, in the center in charcoal black with some red ochre, only a few small hand stencils near the edges, scratched lines, everything in the picture is painted as primitive cave art on stone, only the requested subject is painted, no animals and no people unless the subject is one, filling the whole frame, nothing photographed, no text, no letters, no signature, no watermark.", true),
        ["Chalk Pastel"] = ("soft chalk pastel drawing on dark paper, powdery blended colors, visible chalk strokes, smudged edges, hand-drawn, not a photo, no text, no letters, no signature, no watermark", false),
        ["Claymation"] = ("claymation, stop-motion clay animation style, sculpted clay, handmade miniature clay set, visible fingerprints and tool marks, no text, no letters, no signature, no watermark", false),
        ["Colored Pencil"] = ("colored pencil drawing on textured paper, visible waxy pencil strokes and layered hatching, soft saturated colors, hand-drawn, not a photo, no text, no letters, no signature, no watermark", false),
        ["Comic Book"] = ("classic 1960s printed comic book style, bold black ink outlines, flat primary colors, clearly visible large red and blue Ben-Day halftone dot pattern in the shading and skin, newsprint comic print, bright cheerful colors, natural skin tones and natural hair colors, drawn not photographed, no text, no letters, no signature, no watermark", false),
        ["Crayon Drawing"] = ("wax crayon drawing on white paper, thick waxy crayon strokes, scribbled coloring with visible paper texture, naive hand-drawn look, bright colors, not a photo, no text, no letters, no signature, no watermark", false),
        ["Cross-Stitch"] = ("A flat cross-stitch embroidery artwork seen straight on, the entire picture from edge to edge is made only of tiny X-shaped stitches of colored thread on cream aida cloth with a visible grid of small stitches like pixels, the main subject, the ground, the sky and every object in the background are all made of it, simplified bold shapes with no smooth painted areas, no fine detail, no photographic detail, nothing photographed, no text, no letters, no signature, no watermark.", true),
        ["Crystal Glass"] = ("A flat crystal sculpture artwork seen straight on, the entire picture from edge to edge is made only of clear faceted crystal and glass, transparent with sparkling refractions and light prisms, the main subject, the ground, the sky and every object in the background are all made of it, simplified bold shapes with no smooth painted areas, no fine detail, no photographic detail, nothing photographed, no text, no letters, no signature, no watermark.", true),
        ["Cyberpunk"] = ("cyberpunk style, neon-lit rainy night city, glowing magenta and cyan neon lights, dark atmosphere, no text, no letters, no signature, no watermark", false),
        ["Dark Fantasy"] = ("dark fantasy oil painting, muted earth and charcoal tones, dramatic chiaroscuro, somber rich oil paint, gothic menace, the whole scene dark and moody lit by dim flickering light, the background fits the subject, no text, no letters, no signature, no watermark", false),
        ["Embroidery"] = ("An embroidery artwork made entirely of colored thread stitches on fabric, visible individual stitches and thread texture, filling the whole frame, nothing photographed.", true),
        ["Etching"] = ("etching print on aged yellowed tan paper, deeply bitten rough incised black ink lines with visible scratchy gouges and burr, heavy uneven crosshatching, dark plate tone smudges and a plate mark edge, hand-pulled intaglio print, no color, not a photo, no text, no letters, no signature, no watermark", false),
        ["Fantasy Art"] = ("epic fantasy book cover painting, rich saturated painted colors, dramatic heroic lighting, magical glow and swirling mist around the subject, detailed painted artwork, the subject fits its own natural setting, no text, no letters, no signature, no watermark", false),
        ["Felt Craft"] = ("A felt craft artwork made entirely of cut pieces of colored wool felt stitched together, visible stitches and fuzzy fibers, filling the whole frame, nothing photographed.", true),
        ["Film Noir"] = ("film noir style, black and white, high contrast, dramatic shadows, 1940s detective movie, venetian blind light, moody, no text, no letters, no signature, no watermark", false),
        ["Gouache Painting"] = ("gouache painting on paper, flat opaque matte paint with visible brush marks, limited muted palette, simple bold shapes, mid-century illustration, hand-painted, the subject keeps its described age and appearance, not a photo, no text, no letters, no signature, no watermark", false),
        ["Graphic Oil"] = ("thick textured oil painting on canvas, visible palette-knife and brush texture, rich wet oil paint, bold graphic composition, no text, no letters, no signature, no watermark", false),
        ["Greek Vase Painting"] = ("A flat ancient Greek black-figure vase painting seen straight on, solid black silhouette figures with fine scratched line details on an orange terracotta clay background, a decorative pattern band border, the main subject, the ground and every object are all drawn as black-figure pottery art, filling the whole frame, nothing photographed, no photographic detail, no text, no letters, no numbers, no writing, no signature, no watermark.", true),
        ["Greyscale"] = ("grayscale photograph, full range of grey tones, smooth tonal gradations, no color, no text, no letters, no signature, no watermark", false),
        ["Horror"] = ("eerie atmospheric horror art, deep black shadows, cold sickly green and pale blue tones, unsettling ominous mood, decay and dread, cinematic horror movie lighting, the setting fits the subject, no gore, no blood, not a cartoon, no text, no letters, no signature, no watermark", false),
        ["Icon"] = ("flat vector icon, single bold silhouette centered in frame, minimal geometric design, solid limited color palette, logo-like simplicity, one icon only, no text, no letters, no signature, no watermark", false),
        ["Impressionist"] = ("impressionist painting, soft dabs of color, visible brushstrokes, dappled sunlight, plein air style, no text, no letters, no signature, no watermark", false),
        ["Ink Wash"] = ("traditional sumi-e ink wash painting on aged cream rice paper, the subject large and prominent in the frame with its surroundings suggested by a few brush strokes, a single black ink pigment in varied tones from deep black through many greys to pale wash, everything painted only in black and gray, bold loaded wet brush strokes against dry brush texture, ink bleeding into soft misty grey washes, expressive calligraphic brushwork, one small red seal stamp in a corner, painted with a brush not drawn with a pen, not a photo, no text, no letters, no signature, no watermark", false),
        ["Line Art"] = ("black ink line drawing on white paper, thin outlines only, no color, clean line art, no text, no letters, no signature, no watermark", false),
        ["Linocut"] = ("linocut relief print, bold carved black lines, only two or three flat ink colors on cream paper, visible gouge marks, hand-printed, not a photo, no text, no letters, no signature, no watermark", false),
        ["Lithophane"] = ("A flat lithophane panel seen straight on, a thin carved relief of the subject and its scene in white translucent porcelain with real sculpted depth and carved edges, backlit so thin areas glow bright and thick areas fall into soft shadow, warm white and grey tones only, no color, the carved relief fills the whole frame, nothing photographed, no text, no letters, no signature, no watermark.", true),
        ["Low Poly"] = ("low poly 3D art, everything including the sky, water, mountains and ground is built from large flat-shaded triangles and polygon facets, clearly visible faceted geometry throughout, soft gradient colors, not a photo, no text, no letters, no signature, no watermark", false),
        ["Marker Illustration"] = ("marker illustration drawn with felt-tip markers on white paper, bold visible streaky marker strokes in flat saturated colors, overlapping strokes that look darker where they cross, chisel-tip hatching and scribbled shading, thick black marker outlines, white paper showing through between the strokes, hand-drawn, not a photo, no text, no letters, no signature, no watermark", false),
        ["Mosaic"] = ("A flat mosaic artwork seen straight on, made entirely of small square colored stone tiles set in grout, every part of the picture including the objects is made of tiles, visible tile edges and thin grout lines, filling the whole frame edge to edge, nothing photographed.", true),
        ["Oil Painting"] = ("oil painting on canvas, thick visible brush strokes, painterly texture, classical fine art, no text, no letters, no signature, no watermark", false),
        ["Origami"] = ("origami style, the whole subject made of folded paper, pleats and creases, paper art, no text, no letters, no signature, no watermark", false),
        ["Paper Cut Collage"] = ("A paper cut collage artwork made entirely of many layered cut and torn colored paper pieces glued together, overlapping shapes with soft shadows between the layers, the subject built from many smaller pieces of patterned and plain paper in rich colors, a detailed scene around it, visible paper edges and paper texture, handmade paper craft, filling the whole frame, nothing photographed.", true),
        ["Paper Sculpture"] = ("A sculpted 3D paper diorama, a miniature scene built from stacked folded and curled white and pastel paper forms standing up in a small box, seen from slightly above, sculpted rounded paper shapes with depth, handmade paper texture, soft cast shadows, tactile paper craft model, nothing photographed as a real place", false),
        ["Paper Quilling"] = ("A high relief layered paper quilling artwork seen straight on, made entirely of narrow colored paper strips standing on edge on ivory cardstock, curled into tight coils, teardrop curls, loose scrolls and marquise leaf shapes, with visible cotton paper grain, glue joins and one soft shadow: the main subject keeps its own natural shape and is built from these edge-standing strips following its form, with curved strips tracing its outline and details, the whole scene around it is also made of quilled strips, swirling scrolls, flowers, leaves, waves, clouds and ground, with open ivory paper showing between the shapes, vivid colors, the ivory cardstock fills the whole frame, no frame, no table, no room, nothing photographed, no smooth painted areas, no photographic detail.", true),
        ["Papercut Shadow Box"] = ("A papercut shadow box artwork seen straight on, made of many layers of black and dark brown paper cut into detailed silhouettes, the subject in the front layer with trees, leaves, grass, branches and scenery cut into receding layers behind it, warm amber backlight glowing from behind the layers, soft cast shadows between the layers showing depth, dark box frame edge, filling the whole frame, nothing photographed.", true),
        ["Pencil Sketch"] = ("graphite pencil sketch on white paper, fine hatching and shading, visible pencil strokes, only grey tones, loose unfinished edges, not a photo, no text, no letters, no signature, no watermark", false),
        ["Photorealistic"] = ("natural light photograph, true to life, shallow depth of field, sharp focus, real-world materials and textures, fine natural grain, nothing artificial, no text, no letters, no signature, no watermark", false),
        ["Pixel Art"] = ("16-bit pixel art, big chunky square pixels, limited color palette, retro video game sprite style, no text, no letters, no signature, no watermark", false),
        ["Pointillism"] = ("pointillism painting by Seurat, the whole image made of tiny distinct dots of pure color, no text, no letters, no signature, no watermark", false),
        ["Pop Art"] = ("pop art, bold black outlines, flat bright primary colors, Ben-Day halftone dots, 1960s pop art poster, no text, no letters, no signature, no watermark", false),
        ["Porcelain"] = ("A square Delft blue and white porcelain tile seen straight on, with a hand-painted cobalt blue illustration of the subject and its scene covering the whole tile, bold simple blue brush outlines and shading on glossy white glaze, the picture is the painted design on the tile, small blue corner motifs, filling the whole frame, nothing photographed, no text, no letters, no signature, no watermark.", true),
        ["Psychedelic Poster"] = ("1960s psychedelic poster art, flowing swirling organic shapes, vibrating saturated clashing colors, wavy melting lines, kaleidoscope patterns, hand-drawn, not a photo, no text, no letters, no numbers, no writing, no signature, no watermark", false),
        ["Rotting"] = ("a decaying rotting scene, everything is old and decomposing: mold, mildew, rust, peeling and flaking paint, cracked and crumbling surfaces, wilted and withered rotting plants, moss and fungus growing over everything, murky stains and dripping damp, muted sickly greens browns and greys, abandoned and forgotten, gritty detailed texture, no gore, no blood, not a cartoon, no text, no letters, no signature, no watermark", false),
        ["Scratchboard"] = ("scratchboard illustration, fine white scratched lines on solid black board, engraved hatching, high contrast, only black and white, not a photo, no text, no letters, no signature, no watermark", false),
        ["Silhouette"] = ("pure black silhouette on a bright background, flat black shapes, no detail, no text, no letters, no signature, no watermark", false),
        ["Soft Oil"] = ("classical oil painting on canvas with visible soft blended brush strokes and canvas texture, painterly, every object painted with visible brushwork, not photorealistic, no text, no letters, no signature, no watermark", false),
        ["Stacked Papercut"] = ("A layered paper artwork made entirely of many colorful flat paper sheets stacked on top of each other like a topographic map, each layer a different color with a shadow between every layer, the subject too is a stack of flat colored paper cutouts with smooth cut edges and simple shapes like a children's paper craft, no fur, no skin, no real face, no photographic detail, filling the whole frame, nothing photographed.", true),
        ["Stained Glass"] = ("A flat stained glass panel artwork seen straight on, showing the complete scene with the subject in the middle and its surroundings of sky, water, ground or buildings around it, every object drawn recognizably in glass, any animal or person built from flat panes of colored glass separated by lead lines with no fur, skin or photographic texture, irregularly shaped pieces of colored glass of many sizes held by thick black lead lines that follow the outlines of the objects, glowing jewel colors with light shining through, every part of the picture including the objects is colored glass, filling the whole frame edge to edge, not a photograph of a window, nothing photographed.", true),
        ["Steampunk"] = ("steampunk redesign of the subject, the subject itself fitted with brass gears, cogs, copper pipes, rivets and brass goggles on any animal or person, set in its own natural setting, sepia and bronze tones, no text, no letters, no signature, no watermark", false),
        ["Surrealism"] = ("surrealist painting, a dreamlike scene with impossible scale and placement, floating objects, bent and distorted forms, familiar things in impossible positions, strange dream logic, precise smooth realistic painting, quiet eerie mood, no text, no letters, no signature, no watermark", false),
        ["Topographic Map"] = ("A flat topographic map artwork seen straight on, the entire picture from edge to edge is made only of thin flowing contour lines in brown and green on cream map paper with a few small elevation marks, the subject shown by how the contour lines bend, the main subject, the ground, the sky and every object in the background are all made of it, simplified bold shapes with no smooth painted areas, no fine detail, no photographic detail, nothing photographed, no text, no letters, no signature, no watermark.", true),
        ["Tribal"] = ("tribal art style, bold geometric patterns, ancestral motifs, earth tones, hand-painted ethnic patterns, carved wood and woven textures, no text, no letters, no signature, no watermark", false),
        ["Ukiyo-e Woodblock"] = ("traditional ukiyo-e Japanese woodblock print, flat indigo and muted earth colors, decisive bold contour lines, patterned surfaces, visible carved woodgrain texture, balanced composition, no text, no letters, no signature, no watermark", false),
        ["Baroque"] = ("Baroque painting, dramatic chiaroscuro lighting, deep dark background, strong light and shadow contrast, rich warm colors, dynamic diagonal composition, theatrical grandeur, oil on canvas, no text, no letters, no signature, no watermark", false),
        ["Fauvism"] = ("Fauvism painting, bold unnatural saturated colors, flat simplified forms, thick expressive brushstrokes, emotion over realism, bright pure color blocks, no text, no letters, no signature, no watermark", false),
        ["Retro Futurism"] = ("retro futurism poster illustration, optimistic mid-century science fiction, rounded chrome forms, atomic age design, teal orange and cream palette, clean flat shading, no text, no letters, no signature, no watermark", false),
        ["VHS Analog"] = ("VHS videotape still, analog lo-fi look, scan lines, color bleed, soft blur, tracking noise, faded colors, 1980s home video, no text, no letters, no signature, no watermark", false),
        ["Bauhaus Poster"] = ("Bauhaus poster design, primary red yellow blue with black and cream, bold geometric shapes, asymmetric grid layout, clear hierarchy, flat modernist graphic design, no text, no letters, no signature, no watermark", false),
        ["Tilt-Shift Miniature"] = ("tilt-shift photograph, selective focus with blurred top and bottom, scene looks like a tiny miniature model, saturated colors, high viewpoint, toy-like, no text, no letters, no signature, no watermark", false),
        ["Storybook Illustration"] = ("storybook illustration, ink outlines with soft watercolor washes, fairy-tale mood, warm gentle colors, hand-drawn picture book art, no text, no letters, no signature, no watermark", false),
        ["Coloring Book"] = ("coloring book page, clean thick black outlines on plain white paper, simple shapes, even line weight, no shading, no gray, no color fill, nothing filled in, no text, no letters, no signature, no watermark", false),
        ["Underwater"] = ("underwater scene, the subject beneath the ocean surface, blue-green water, soft rays of sunlight from above, floating bubbles and particles, gentle light caustics, drifting seaweed and a few small fish in the distance, no text, no letters, no signature, no watermark", false),
        ["Sci-Fi Tech"] = ("science fiction design, the subject rebuilt as advanced future technology, sleek smooth metal and white composite panels, glowing blue light seams, holographic interface details, clean studio lighting, high-tech concept art, no text, no letters, no signature, no watermark", false),
        ["Vintage Photo"] = ("aged vintage photograph, faded yellowed Kodak film, muted desaturated colors, warm sepia cast, heavy film grain, dust and scratches, worn old print, 1970s analog photo, no text, no letters, no signature, no watermark", false),
        ["Voxel Art"] = ("voxel art, the whole scene built from small cubes like blocky 3D pixels, cubic shapes, bright colors, soft isometric lighting, not a photo, no text, no letters, no signature, no watermark", false),
        ["Watercolor"] = ("watercolor painting, transparent washes of color bleeding together on white paper, loose wet brushwork, no text, no letters, no signature, no watermark", false),
        ["Wax Sculpture"] = ("A sculpted candle wax miniature, the whole subject molded from smooth glossy colored wax, soft translucent glow where light passes through the thin parts, rounded melted edges, a few wax drips, resting on a small wax base, soft studio light, handmade wax craft, nothing photographed as a real place", false),
        ["X-Ray"] = ("X-ray illustration of the whole scene, the entire picture is rendered only as a glowing translucent blue and white radiograph on a solid black background: the main subject, the ground, the sky, the water and every object appear as see-through blue-white glow showing their inner structure, no other colors anywhere, no warm colors, no photographic color, no wooden table, no real scenery, nothing photographed, no text, no letters, no signature, no watermark.", false),
        ["Zentangle"] = ("A highly detailed ornate pen and ink Zentangle artwork on cream paper, the whole scene and everything in it drawn in fine line detail with dense cross-hatching, its surfaces and edges filled with tiny tangle patterns, the background packed with intricate repeating patterns of swirls, dots, scales, leaves and waves, black ink only, no color, flat and seen straight on, nothing photographed, no text, no letters, no signature, no watermark.", true),
    };

    // Optional SDXL-only wording for the few styles where one shared text cannot work for both engines (SDXL turns "made of X" into a
    // photo of a real object, or adds a woman to every Art Nouveau picture). A style listed here uses this text on SDXL and the shared
    // table text on Klein. Keep this list short: the shared text should stay the default.
    private static readonly Dictionary<string, (string Text, bool ArtworkFirst)> SdxlOverrides = new()
    {
        ["Greek Vase Painting"] = new("drawn as ancient Greek black-figure pottery art: solid black silhouettes with fine scratched line details on orange terracotta clay, flat side view, only the subject itself is drawn, every building, boat or object shown in black-figure style, decorative meander border around the edge, no pot, no jar, no amphora, no text, no letters, no signature, no watermark", false),
        ["Icon"] = new("a single large logo icon, one bold flat vector silhouette filling the center of the frame, one single object only, minimal geometric design, solid limited color palette, plain background, logo-like simplicity, no text, no letters, no signature, no watermark", false),
        ["Paper Cut Collage"] = new("A flat paper cut collage picture seen straight on, made of flat layered torn and cut colored and patterned paper pieces glued down and overlapping like a patchwork, showing only the requested subject as a clearly recognizable picture with its typical details, large in the center of the frame, a plain paper background around it, simple flat shapes, thin shadows only at the paper edges, visible paper texture, handmade paper craft, nothing photographed.", true),
        ["Paper Sculpture"] = new("A sculpted 3D paper diorama in one rectangular shallow white paper box with four short straight sides, seen from above at a three-quarter angle looking down into the box, one single large main subject sculpted from stacked, curled and rounded white and pastel paper standing in the middle, small paper details filling the rest of the box floor, no tall back wall, sculpted soft paper shapes with depth, handmade paper texture, soft cast shadows, tactile paper craft model, plain light background around the box", false),
        ["Colored Pencil"] = new("a hand-drawn colored pencil drawing, bold scribbled pencil strokes you can see one by one, diagonal hatching and crosshatching in many colors, white paper showing between the strokes, rough outlines drawn in pencil, simple shapes, like an artist's sketchbook page, no smooth blending, not a photo, no text, no letters, no signature, no watermark", false),
        ["Art Nouveau"] = new("Art Nouveau poster illustration, the requested subject in the center surrounded by flowing curved lines, lilies, irises, vines and an ornate arched floral border, flat muted colors of sage green, ochre, dusty rose and cream with dark outlines, elegant decorative design, not a photo, no text, no letters, no signature, no watermark", false),
        ["Blueprint"] = new("A blueprint technical drawing of that subject, thin white lines on deep blue paper, fine grid and measurement ticks, the subject drawn as a clean engineering diagram outline, nothing filled with color, no readable text", false),
        ["Crystal Glass"] = new("A sculpture of that subject made entirely of clear faceted crystal glass with sparkling refractions and light prisms, the whole subject shown complete, standing on a plain background, nothing photographed as a real scene", false),
        ["Lithophane"] = new("A lithophane, a thin backlit white porcelain panel with a smooth carved relief of that subject only, glowing warm white, the subject alone on a plain smooth background, no trees, no ornate frame, no other people, no color", false),
    };

    // Klein-only wording, same idea as SdxlOverrides: used instead of the shared text on Klein (paper tints that came out white, scene words that
    // gave every subject the same backdrop, styles Klein could not draw from the shared text).
    private static readonly Dictionary<string, (string Text, bool ArtworkFirst)> KleinOverrides = new()
    {
        ["Crystal Glass"] = new("A miniature sculpture of that whole subject, every part of it carved from clear faceted crystal glass with sparkling refractions and light prisms, placed on a plain white surface, nothing photographed as a real scene", false),
        ["Rotting"] = new("a decaying rotting scene in which the requested subject itself is clearly shown in the picture, weathered and decayed, with nobody else added: mold, mildew, rust, peeling and flaking paint, cracked surfaces, wilted rotting plants and moss and fungus growing over and around them, murky stains and dripping damp, muted sickly greens browns and greys, gritty detailed texture, no gore, no blood, not a cartoon, no text, no letters, no signature, no watermark", false),
        ["Mosaic"] = new("A flat Roman floor mosaic seen straight on, the picture built from thousands of small square stone tesserae in earthy colors with thin dark grout lines between every tile, every part of the picture including the subject and its background is made of tiles, filling the whole frame edge to edge, nothing photographed.", true),
        ["Zentangle"] = new("A highly detailed ornate pen and ink Zentangle artwork on aged yellowed tan paper, the whole scene and everything in it drawn in fine line detail with dense cross-hatching, its surfaces and edges filled with tiny tangle patterns, the background packed with intricate repeating patterns of swirls, dots, scales, leaves and waves, black ink only, no color, flat and seen straight on, nothing photographed, no text, no letters, no signature, no watermark.", true),
        ["Anime"] = new("Japanese anime style, 2D anime illustration, manga art, clean thin dark outlines, flat cel shading, only people and animals have big expressive anime eyes, a simple painted anime background that matches the subject, studio anime still, drawn not photographic, no text, no letters, no signature, no watermark", false),
    };

    // Short negative prompts, used only by engines that act on them (SDXL). Greyscale: "color, sepia" cut SDXL's colour tint
    // from about 22% of pixels to about 5% with the same prompt; Klein is unaffected either way.
    private static readonly Dictionary<string, string> Negatives = new()
    {
        ["Greyscale"] = "color, sepia",
        ["Icon"] = "many buildings, multiple houses, row of houses, sheet of icons, icon set, grid, pattern, tiled, repeating, collection, several icons, small icons, city, street, scenery",
        ["Paper Cut Collage"] = "3d, sculpted, diorama, box, deep layers, depth, abstract, starburst, spiral, fan, radial pattern, mandala, only paper scraps, landscape, forest, trees, mountains, deer, photograph",
        ["Paper Sculpture"] = "origami, sharp angular folds, folded paper figure, box flaps, lid standing up, cardboard, tall walls, back wall, empty background, round tray, circular, bowl, plate, oval, dish, many animals, group, crowd, pack, two, photograph",
        ["Colored Pencil"] = "photograph, smooth, blended, airbrushed, digital painting, realistic, fine detail, 3d render, oil painting",
        ["Cave Painting"] = "crowd, many figures, many animals, hunters, group of people, red wall, orange wall",
        ["Art Nouveau"] = "woman, girl, female figure, face, portrait",
        ["Porcelain"] = "photograph, plate, real scenery",
        ["Tilt-Shift Miniature"] = "hands, fingers, human hand, holding",
    };

    /// <summary>Styles one engine cannot draw convincingly (tested in the gallery review). SDXL treats "made of glass / porcelain / light" as a
    /// photo of a real object, so these are listed for Klein only; the style list hides them while SDXL is selected.</summary>
    private static readonly HashSet<string> SdxlUnavailable =
    [
        "Stacked Papercut",
        "Topographic Map",
        "X-Ray",
    ];

    /// <summary>Styles Klein does not draw well (gallery review); hidden while Klein is selected.</summary>
    private static readonly HashSet<string> KleinUnavailable =
    [
        "Cross-Stitch",
        "Pixel Art",
    ];

    public static bool IsOfferedOn(string engineId, string style) =>
        engineId == Engines.Sdxl.Id ? !SdxlUnavailable.Contains(style) : !KleinUnavailable.Contains(style);

    /// <summary>Per-style guidance (CFG) for SDXL, picked by eye from a sweep of every style at 1.0 to 3.5 (2.0 elsewhere). Higher CFG
    /// follows the prompt harder (more contrast and scene detail); lower lets the style apply more evenly. Klein always uses 1.0.</summary>
    private static readonly Dictionary<string, float> SdxlGuidance = new()
    {
        ["Art Nouveau"] = 2.5f,
        ["Cave Painting"] = 1.0f,
        ["Comic Book"] = 2.5f,
        ["Mosaic"] = 1.0f,
        ["Paper Cut Collage"] = 1.5f,
    };

    public static float GuidanceFor(string engineId, string style, float fallback) =>
        engineId == Engines.Sdxl.Id ? SdxlGuidance.GetValueOrDefault(style, fallback) : fallback;

    public static string BuildNegative(string engineId, string style) =>
        engineId == Engines.Klein.Id ? "" : Negatives.GetValueOrDefault(style, "");

    public static string Build(string engineId, string userPrompt, string style)
    {
        var prompt = userPrompt.Trim();
        if (style == "None" || prompt.Length == 0)
            return prompt;

        var overrides = engineId == Engines.Sdxl.Id ? SdxlOverrides : KleinOverrides;
        if (!overrides.TryGetValue(style, out var entry) && !Klein.TryGetValue(style, out entry))
            return prompt;

        var subject = prompt.TrimEnd('.', '!', '?', ' ');
        return entry.ArtworkFirst
            ? $"{entry.Text} The artwork depicts {subject}."
            : $"{subject}. {entry.Text}.";
    }
}

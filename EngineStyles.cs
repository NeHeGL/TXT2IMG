namespace TXT2IMG;

/// <summary>
/// Per-style wording for the Klein engine. It follows plain sentences, so a style is one
/// descriptive clause after the subject: "{your prompt}. {style text}." The paper-craft styles are
/// artwork-first ("A kirigami paper artwork made entirely of ... The artwork depicts {your prompt}.") because
/// these models otherwise photograph a paper object instead of making the whole picture out of paper.
/// The engine uses no negative prompt, so each text states what to avoid.
/// </summary>
public static class EngineStyles
{
    private static readonly Dictionary<string, (string Text, bool ArtworkFirst)> Klein = new()
    {
        ["3D Render"] = ("3D animated movie frame, stylized CGI, rounded shapes, simplified smooth surfaces, vibrant saturated colors, cartoon proportions, clearly not photorealistic, no text, no letters, no signature, no watermark", false),  // X_3D_Render
        ["Anime"] = ("Japanese anime style, 2D anime illustration, manga art, clean thin dark outlines, flat cel shading, big expressive anime eyes, painted anime sky and clouds, studio anime still, drawn not photographic, no text, no letters, no signature, no watermark", false),  // X2_Anime
        ["Black & White"] = ("black and white photograph, entirely grayscale with no color, sharp monochrome, rich contrast, no text, no letters, no signature, no watermark", false),  // X_Black_White
        ["Cartoon"] = ("classic hand-painted 2D animated fairy-tale feature film style, smooth flowing ink lines, expressive charming characters, lush painted backgrounds, warm saturated colors, hand-drawn cel animation, not realistic, no text, no letters, no signature, no watermark", false),  // X2_Cartoon
        ["Claymation"] = ("claymation, stop-motion clay animation style, sculpted clay, handmade miniature clay set, visible fingerprints and tool marks, no text, no letters, no signature, no watermark", false),  // X_Claymation
        ["Comic Book"] = ("classic 1960s printed comic book style, bold black ink outlines, flat primary colors, clearly visible large red and blue Ben-Day halftone dot pattern in the shading and skin, newsprint comic print, bright cheerful colors, natural skin tones and natural hair colors, drawn not photographed, no text, no letters, no signature, no watermark", false),  // X2_Comic_Book
        ["Cubist"] = ("cubist painting by Picasso, the whole subject broken into fragmented angular geometric planes shown from multiple viewpoints at once, flat muted colors, abstract, nothing realistic, not a photo, no text, no letters, no signature, no watermark", false),  // X2_Cubist
        ["Cyberpunk"] = ("cyberpunk style, neon-lit rainy night city, glowing magenta and cyan neon lights, dark atmosphere, no text, no letters, no signature, no watermark", false),  // X_Cyberpunk
        ["Dark Fantasy"] = ("dark fantasy oil painting, medieval twilight wilderness, muted earth and charcoal tones, dramatic chiaroscuro, somber rich oil paint, the whole scene dark and moody lit by dim torchlight, no text, no letters, no signature, no watermark", false),  // X_Dark_Fantasy
        ["Fantasy Art"] = ("medieval fantasy painting, a swords and sorcery fantasy world of castles, knights and magic, the subject placed inside a medieval fantasy setting, rich saturated painted colors, heroic and epic, detailed painted artwork, no text, no letters, no signature, no watermark", false),  // X_Fantasy_Art
        ["Film Noir"] = ("film noir style, black and white, high contrast, dramatic shadows, 1940s detective movie, venetian blind light, moody, no text, no letters, no signature, no watermark", false),  // X_Film_Noir
        ["Futuristic"] = ("futuristic sci-fi, bright clean daylight, sleek white and gold high-tech design with smooth stealth curves, warm sunlight, glowing amber light rings and light strips, airy optimistic mood, polished white reflective floor, glass and white curved architecture, no text, no letters, no signature, no watermark", false),  // X_Futuristic
        ["Graphic Oil"] = ("thick textured oil painting on canvas, visible palette-knife and brush texture, rich wet oil paint, bold graphic composition, no text, no letters, no signature, no watermark", false),  // X_Graphic_Oil
        ["Horror"] = ("eerie atmospheric horror art, deep black shadows, thick creeping fog, cold sickly green and pale moonlight blue tones, unsettling ominous mood, decay and dread, faint figures and shapes lurking in the darkness, cinematic horror movie lighting, no gore, no blood, not a cartoon, no text, no letters, no signature, no watermark", false),  // new
        ["Rotting"] = ("a decaying rotting scene, everything is old and decomposing: mold, mildew, rust, peeling and flaking paint, cracked and crumbling surfaces, wilted and withered rotting plants, moss and fungus growing over everything, murky stains and dripping damp, muted sickly greens browns and greys, abandoned and forgotten, gritty detailed texture, no gore, no blood, not a cartoon, no text, no letters, no signature, no watermark", false),  // new
        ["Icon"] = ("flat vector icon, single bold silhouette centered in frame, minimal geometric design, solid limited color palette, logo-like simplicity, one icon only, no text, no letters, no signature, no watermark", false),  // X_Icon
        ["Impressionist"] = ("impressionist painting, soft dabs of color, visible brushstrokes, dappled sunlight, plein air style, no text, no letters, no signature, no watermark", false),  // X_Impressionist
        ["Ink Wash"] = ("traditional sumi-e ink wash painting on aged cream rice paper with visible mulberry fibers, a single black ink pigment in three tonal values only, deep black, mid grey and pale grey wash, everything including animals and people painted only in black and gray, loaded wet brush strokes against dry brush texture, soft misty grey gradients fading into large areas of empty paper, minimalist, one small red seal stamp in a corner, painted with a brush not drawn with a pen, not a photo, no text, no letters, no signature, no watermark", false),  // X2_Ink_Wash
        ["Kirigami"] = ("A kirigami paper artwork made entirely of intricately cut and folded cream paper, layered paper cut-out scene, handmade paper craft, visible paper edges, filling the whole frame, nothing photographed.", true),  // X5_Kirigami
        ["Line Art"] = ("black ink line drawing on white paper, thin outlines only, no color, clean line art, no text, no letters, no signature, no watermark", false),  // X_Line_Art
        ["Oil Painting"] = ("oil painting on canvas, thick visible brush strokes, painterly texture, classical fine art, no text, no letters, no signature, no watermark", false),  // X_Oil_Painting
        ["Origami"] = ("origami style, the whole subject made of folded paper, pleats and creases, paper art, no text, no letters, no signature, no watermark", false),  // X_Origami
        ["Paper Cut Collage"] = ("A paper cut collage artwork made entirely of layered cut colored paper shapes glued together, handmade paper craft, visible paper edges, filling the whole frame, nothing photographed.", true),  // X5_Paper_Cut_Collage
        ["Paper Quilling"] = ("A high relief layered paper quilling artwork seen straight on, made entirely of narrow colored paper strips standing on edge on ivory cardstock, curled into tight coils, teardrop curls, loose scrolls and marquise leaf shapes, with visible cotton paper grain, glue joins and one soft shadow: the main subject keeps its own natural shape and is built from these edge-standing strips following its form, with curved strips tracing its outline and details, the whole scene around it is also made of quilled strips, swirling scrolls, flowers, leaves, waves, clouds and ground, with open ivory paper showing between the shapes, vivid colors, the ivory cardstock fills the whole frame, no frame, no table, no room, nothing photographed, no smooth painted areas, no photographic detail.", true),  // X5_Paper_Quilling
        ["Papercut Shadow Box"] = ("A papercut shadow box artwork made entirely of layered black paper silhouettes with backlit glow and deep cast shadows, dark, filling the whole frame, nothing photographed.", true),  // X5_Papercut_Shadow_Box
        ["Photorealistic"] = ("natural light photograph, true to life, shallow depth of field, sharp focus, real-world materials, fine natural grain, realistic skin and fur, nothing artificial, no text, no letters, no signature, no watermark", false),  // X_Photorealistic
        ["Pixel Art"] = ("16-bit pixel art, big chunky square pixels, limited color palette, retro video game sprite style, no text, no letters, no signature, no watermark", false),  // X_Pixel_Art
        ["Pointillism"] = ("pointillism painting by Seurat, the whole image made of tiny distinct dots of pure color, no text, no letters, no signature, no watermark", false),  // X_Pointillism
        ["Pop Art"] = ("pop art, bold black outlines, flat bright primary colors, Ben-Day halftone dots, 1960s pop art poster, no text, no letters, no signature, no watermark", false),  // X_Pop_Art
        ["Silhouette"] = ("pure black silhouette on a bright background, flat black shapes, no detail, no text, no letters, no signature, no watermark", false),  // X_Silhouette
        ["Soft Oil"] = ("classical oil painting on canvas with visible soft blended brush strokes and canvas texture, painterly, every object including vehicles painted with visible brushwork, not photorealistic, no text, no letters, no signature, no watermark", false),  // X2_Soft_Oil
        ["Stacked Papercut"] = ("A layered paper artwork made entirely of many colorful flat paper sheets stacked on top of each other like a topographic map, each layer a different color with shadow between every layer. The main subject is also cut out of the same flat colored paper, built from a few simplified flat paper shapes with smooth edges and no fine detail, no fur, no skin texture, no photographic detail, clearly made of paper like everything else, filling the whole frame, nothing photographed.", true),  // X5_Stacked_Papercut
        ["Steampunk"] = ("steampunk style, brass gears and cogs, copper pipes, Victorian industrial machinery, steam, rivets, sepia and bronze tones, no text, no letters, no signature, no watermark", false),  // X_Steampunk
        ["Tribal"] = ("tribal art style, bold geometric patterns, ancestral motifs, earth tones, hand-painted ethnic patterns, carved wood and woven textures, no text, no letters, no signature, no watermark", false),  // X_Tribal
        ["Vintage Photo"] = ("aged vintage photograph, faded yellowed Kodak film, muted desaturated colors, warm sepia cast, heavy film grain, dust and scratches, worn old print, 1970s analog photo, no text, no letters, no signature, no watermark", false),  // X_Vintage_Photo
        ["Watercolor"] = ("watercolor painting, transparent washes of color bleeding together on white paper, loose wet brushwork, no text, no letters, no signature, no watermark", false),  // X_Watercolor
        ["Zentangle"] = ("A Zentangle drawing on a small square white paper tile, made only with a black fineliner pen: the subject is drawn as a bold simple outline shape, and the subject and the background are divided into sections, each section filled with a different repeating tangle pattern made of dots, straight lines, simple curves, S-curves, circles and orbs, with light pencil shading, black ink on white paper only, no color, flat and seen straight on, every part including the objects is pen patterns, nothing photographed, no text, no letters, no signature, no watermark.", true),  // X_Zentangle
        ["Stained Glass"] = ("A flat stained glass panel artwork seen straight on, made entirely of small pieces of colored glass held together by thick black lead lines, every part of the picture including the objects is colored glass, glowing jewel colors, filling the whole frame edge to edge, not a photograph of a window, nothing photographed.", true),  // new
        ["Mosaic"] = ("A flat mosaic artwork seen straight on, made entirely of small square colored stone tiles set in grout, every part of the picture including the objects is made of tiles, visible tile edges and thin grout lines, filling the whole frame edge to edge, nothing photographed.", true),  // new
        ["Linocut"] = ("linocut relief print, bold carved black lines, only two or three flat ink colors on cream paper, visible gouge marks, hand-printed, not a photo, no text, no letters, no signature, no watermark", false),  // new
        ["Pencil Sketch"] = ("graphite pencil sketch on white paper, fine hatching and shading, visible pencil strokes, only grey tones, loose unfinished edges, not a photo, no text, no letters, no signature, no watermark", false),  // new
        ["Colored Pencil"] = ("colored pencil drawing on textured paper, visible waxy pencil strokes and layered hatching, soft saturated colors, hand-drawn, not a photo, no text, no letters, no signature, no watermark", false),  // new
        ["Art Nouveau"] = ("Art Nouveau illustration in the style of Alphonse Mucha, flowing curved lines, ornate floral decorative border, flat muted color, elegant, not a photo, no text, no letters, no signature, no watermark", false),  // new
        ["Gouache Painting"] = ("gouache painting on paper, flat opaque matte paint with visible brush marks, limited muted palette, simple bold shapes, mid-century illustration, hand-painted, the subject keeps its described age and appearance, not a photo, no text, no letters, no signature, no watermark", false),  // new
        ["Art Deco Poster"] = ("Art Deco poster illustration, bold symmetrical geometric shapes, black and gold with teal accents, sunburst rays, sleek streamlined 1920s style, flat decorative color, not a photo, no text, no letters, no signature, no watermark", false),  // new
        ["Synthwave"] = ("synthwave retro 1980s illustration, purple and hot pink neon gradient sky with a large striped setting sun, glowing neon grid, chrome highlights, outrun style, not a photo, no text, no letters, no signature, no watermark", false),  // new
        ["Low Poly"] = ("low poly 3D art, everything including the sky, water, mountains and ground is built from large flat-shaded triangles and polygon facets, clearly visible faceted geometry throughout, soft gradient colors, not a photo, no text, no letters, no signature, no watermark", false),  // new
        ["Voxel Art"] = ("voxel art, the whole scene built from small cubes like blocky 3D pixels, cubic shapes, bright colors, soft isometric lighting, not a photo, no text, no letters, no signature, no watermark", false),  // new
        ["Blueprint"] = ("A blueprint technical drawing artwork made entirely of thin white lines on deep blue paper, with a fine grid and measurement ticks, every object drawn only as a white outline, nothing filled with color or texture, nothing photographed, no readable text.", true),  // new
        ["Scratchboard"] = ("scratchboard illustration, fine white scratched lines on solid black board, engraved hatching, high contrast, only black and white, not a photo, no text, no letters, no signature, no watermark", false),  // new
        ["Crayon Drawing"] = ("wax crayon drawing on white paper, thick waxy crayon strokes, scribbled coloring with visible paper texture, naive hand-drawn look, bright colors, not a photo, no text, no letters, no signature, no watermark", false),  // new
        ["Felt Craft"] = ("A felt craft artwork made entirely of cut pieces of colored wool felt stitched together, visible stitches and fuzzy fibers, filling the whole frame, nothing photographed.", true),  // new
        ["Embroidery"] = ("An embroidery artwork made entirely of colored thread stitches on fabric, visible individual stitches and thread texture, filling the whole frame, nothing photographed.", true),  // new
        ["Chalk Pastel"] = ("soft chalk pastel drawing on dark paper, powdery blended colors, visible chalk strokes, smudged edges, hand-drawn, not a photo, no text, no letters, no signature, no watermark", false),  // new
    };

    public static string Build(string engineId, string userPrompt, string style)
    {
        var prompt = userPrompt.Trim();
        if (style == "None" || prompt.Length == 0)
            return prompt;

        var table = Klein; // one engine today; engineId stays so a second can be added
        if (!table.TryGetValue(style, out var entry))
            return prompt;

        var subject = prompt.TrimEnd('.', '!', '?', ' ');
        return entry.ArtworkFirst
            ? $"{entry.Text} The artwork depicts {subject}."
            : $"{subject}. {entry.Text}.";
    }
}

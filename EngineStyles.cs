namespace TXT2IMG;

/// <summary>
/// Per-style wording for the Klein and Z-Image engines. Both follow plain sentences, so a style is one
/// descriptive clause after the subject: "{your prompt}. {style text}." The paper-craft styles are
/// artwork-first ("A kirigami paper artwork made entirely of ... The artwork depicts {your prompt}.") because
/// these models otherwise photograph a paper object instead of making the whole picture out of paper.
/// Neither engine uses a negative prompt, so each text states what to avoid.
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
        ["Icon"] = ("flat vector icon, single bold silhouette centered in frame, minimal geometric design, solid limited color palette, logo-like simplicity, one icon only, no text, no letters, no signature, no watermark", false),  // X_Icon
        ["Impressionist"] = ("impressionist painting, soft dabs of color, visible brushstrokes, dappled sunlight, plein air style, no text, no letters, no signature, no watermark", false),  // X_Impressionist
        ["Ink Wash"] = ("black ink brush drawing on white rice paper, expressive brush line work with fine hatching and light grey ink wash, a few red seal stamps and calligraphy characters, mostly black and white, not a photo, no text, no letters, no signature, no watermark", false),  // X2_Ink_Wash
        ["Kirigami"] = ("A kirigami paper artwork made entirely of intricately cut and folded cream paper, layered paper cut-out scene, handmade paper craft, visible paper edges, filling the whole frame, nothing photographed.", true),  // X5_Kirigami
        ["Line Art"] = ("black ink line drawing on white paper, thin outlines only, no color, clean line art, no text, no letters, no signature, no watermark", false),  // X_Line_Art
        ["Oil Painting"] = ("oil painting on canvas, thick visible brush strokes, painterly texture, classical fine art, no text, no letters, no signature, no watermark", false),  // X_Oil_Painting
        ["Origami"] = ("origami style, the whole subject made of folded paper, pleats and creases, paper art, no text, no letters, no signature, no watermark", false),  // X_Origami
        ["Paper Cut Collage"] = ("A paper cut collage artwork made entirely of layered cut colored paper shapes glued together, handmade paper craft, visible paper edges, filling the whole frame, nothing photographed.", true),  // X5_Paper_Cut_Collage
        ["Paper Quilling"] = ("A paper quilling artwork made entirely of tightly rolled paper coils, spirals and loops of colored paper strips standing on edge, filling the whole frame, nothing photographed.", true),  // X5_Paper_Quilling
        ["Papercut Shadow Box"] = ("A papercut shadow box artwork made entirely of layered black paper silhouettes with backlit glow and deep cast shadows, dark, filling the whole frame, nothing photographed.", true),  // X5_Papercut_Shadow_Box
        ["Photorealistic"] = ("natural light photograph, true to life, shallow depth of field, sharp focus, real-world materials, fine natural grain, realistic skin and fur, nothing artificial, no text, no letters, no signature, no watermark", false),  // X_Photorealistic
        ["Pixel Art"] = ("16-bit pixel art, big chunky square pixels, limited color palette, retro video game sprite style, no text, no letters, no signature, no watermark", false),  // X_Pixel_Art
        ["Pointillism"] = ("pointillism painting by Seurat, the whole image made of tiny distinct dots of pure color, no text, no letters, no signature, no watermark", false),  // X_Pointillism
        ["Pop Art"] = ("pop art, bold black outlines, flat bright primary colors, Ben-Day halftone dots, 1960s pop art poster, no text, no letters, no signature, no watermark", false),  // X_Pop_Art
        ["Silhouette"] = ("pure black silhouette on a bright background, flat black shapes, no detail, no text, no letters, no signature, no watermark", false),  // X_Silhouette
        ["Soft Oil"] = ("classical oil painting on canvas with visible soft blended brush strokes and canvas texture, painterly, every object including vehicles painted with visible brushwork, not photorealistic, no text, no letters, no signature, no watermark", false),  // X2_Soft_Oil
        ["Stacked Papercut"] = ("A layered paper artwork made entirely of many colorful flat paper sheets stacked on top of each other like a topographic map, each layer a different color with shadow between every layer, filling the whole frame, nothing photographed.", true),  // X5_Stacked_Papercut
        ["Steampunk"] = ("steampunk style, brass gears and cogs, copper pipes, Victorian industrial machinery, steam, rivets, sepia and bronze tones, no text, no letters, no signature, no watermark", false),  // X_Steampunk
        ["Tribal"] = ("tribal art style, bold geometric patterns, ancestral motifs, earth tones, hand-painted ethnic patterns, carved wood and woven textures, no text, no letters, no signature, no watermark", false),  // X_Tribal
        ["Vintage Photo"] = ("aged vintage photograph, faded yellowed Kodak film, muted desaturated colors, warm sepia cast, heavy film grain, dust and scratches, worn old print, 1970s analog photo, no text, no letters, no signature, no watermark", false),  // X_Vintage_Photo
        ["Watercolor"] = ("watercolor painting, transparent washes of color bleeding together on white paper, loose wet brushwork, no text, no letters, no signature, no watermark", false),  // X_Watercolor
        ["Zentangle"] = ("zentangle ink drawing, intricate black and white repeating patterns, no text, no letters, no signature, no watermark", false),  // X_Zentangle
    };

    private static readonly Dictionary<string, (string Text, bool ArtworkFirst)> ZImage = new()
    {
        ["3D Render"] = ("3D animated movie frame, stylized CGI, rounded shapes, simplified smooth surfaces, vibrant saturated colors, cartoon proportions, clearly not photorealistic, no text, no letters, no signature, no watermark", false),  // X_3D_Render
        ["Anime"] = ("Japanese anime style, 2D anime illustration, manga art, clean thin dark outlines, flat cel shading, big expressive anime eyes, painted anime sky and clouds, studio anime still, drawn not photographic, no text, no letters, no signature, no watermark", false),  // X2_Anime
        ["Black & White"] = ("black and white photograph, entirely grayscale with no color, sharp monochrome, rich contrast, no text, no letters, no signature, no watermark", false),  // X_Black_White
        ["Cartoon"] = ("classic hand-painted 2D animated fairy-tale feature film style, smooth flowing ink lines, expressive charming characters, lush painted backgrounds, warm saturated colors, hand-drawn cel animation, not realistic, no text, no letters, no signature, no watermark", false),  // X2_Cartoon
        ["Claymation"] = ("claymation, stop-motion clay animation style, sculpted clay, handmade miniature clay set, visible fingerprints and tool marks, no text, no letters, no signature, no watermark", false),  // X_Claymation
        ["Comic Book"] = ("classic 1960s printed comic book style, bold black ink outlines, flat primary colors, clearly visible large red and blue Ben-Day halftone dot pattern in the shading and skin, newsprint comic print, bright cheerful colors, natural skin tones and natural hair colors, drawn not photographed, no text, no letters, no signature, no watermark", false),  // X2_Comic_Book
        ["Cubist"] = ("cubist painting by Picasso, the whole subject broken into fragmented angular geometric planes shown from multiple viewpoints at once, flat muted colors, abstract, nothing realistic, not a photo, no text, no letters, no signature, no watermark", false),  // X2_Cubist
        ["Cyberpunk"] = ("cyberpunk style, neon-lit rainy night city, glowing magenta and cyan neon lights, dark atmosphere, people wear futuristic cyberpunk clothing with glowing neon accents and cybernetic details, no text, no letters, no signature, no watermark", false),  // X2_Cyberpunk
        ["Dark Fantasy"] = ("dark fantasy oil painting, medieval twilight wilderness, muted earth and charcoal tones, dramatic chiaroscuro, somber rich oil paint, the whole scene dark and moody lit by dim torchlight, no text, no letters, no signature, no watermark", false),  // X_Dark_Fantasy
        ["Fantasy Art"] = ("medieval fantasy painting, a swords and sorcery fantasy world of castles, knights and magic, the subject placed inside a medieval fantasy setting, rich saturated painted colors, heroic and epic, detailed painted artwork, no text, no letters, no signature, no watermark", false),  // X_Fantasy_Art
        ["Film Noir"] = ("film noir style, black and white, high contrast, dramatic shadows, 1940s detective movie, venetian blind light, moody, no text, no letters, no signature, no watermark", false),  // X_Film_Noir
        ["Futuristic"] = ("futuristic sci-fi, bright clean daylight, sleek white and gold high-tech design with smooth stealth curves, warm sunlight, glowing amber light rings and light strips, airy optimistic mood, polished white reflective floor, glass and white curved architecture, no text, no letters, no signature, no watermark", false),  // X_Futuristic
        ["Graphic Oil"] = ("thick textured oil painting on canvas, visible palette-knife and brush texture, rich wet oil paint, bold graphic composition, no text, no letters, no signature, no watermark", false),  // X_Graphic_Oil
        ["Icon"] = ("flat vector icon, single bold silhouette centered in frame, minimal geometric design, solid limited color palette, logo-like simplicity, one icon only, no text, no letters, no signature, no watermark", false),  // X_Icon
        ["Impressionist"] = ("impressionist painting, soft dabs of color, visible brushstrokes, dappled sunlight, plein air style, no text, no letters, no signature, no watermark", false),  // X_Impressionist
        ["Ink Wash"] = ("black ink brush drawing on white rice paper, expressive brush line work with fine hatching and light grey ink wash, a few red seal stamps and calligraphy characters, mostly black and white, not a photo, no text, no letters, no signature, no watermark", false),  // X2_Ink_Wash
        ["Kirigami"] = ("A kirigami paper artwork made entirely of intricately cut and folded cream paper, layered paper cut-out scene, handmade paper craft, visible paper edges, filling the whole frame, nothing photographed.", true),  // X5_Kirigami
        ["Line Art"] = ("black ink line drawing on white paper, thin outlines only, no color, clean line art, no text, no letters, no signature, no watermark", false),  // X_Line_Art
        ["Oil Painting"] = ("oil painting on canvas, thick visible brush strokes, painterly texture, classical fine art, no text, no letters, no signature, no watermark", false),  // X_Oil_Painting
        ["Origami"] = ("origami style, the whole subject made of folded paper, pleats and creases, paper art, no text, no letters, no signature, no watermark", false),  // X_Origami
        ["Paper Cut Collage"] = ("A paper cut collage artwork made entirely of layered cut colored paper shapes glued together, handmade paper craft, visible paper edges, filling the whole frame, nothing photographed.", true),  // X5_Paper_Cut_Collage
        ["Paper Quilling"] = ("A paper quilling artwork made entirely of tightly rolled paper coils, spirals and loops of colored paper strips standing on edge, filling the whole frame, nothing photographed.", true),  // X5_Paper_Quilling
        ["Papercut Shadow Box"] = ("A papercut shadow box artwork made entirely of layered black paper silhouettes with backlit glow and deep cast shadows, dark, filling the whole frame, nothing photographed.", true),  // X5_Papercut_Shadow_Box
        ["Photorealistic"] = ("natural light photograph, true to life, shallow depth of field, sharp focus, real-world materials, fine natural grain, realistic skin and fur, nothing artificial, no text, no letters, no signature, no watermark", false),  // X3_Photorealistic
        ["Pixel Art"] = ("16-bit pixel art, big chunky square pixels, limited color palette, retro video game sprite style, no text, no letters, no signature, no watermark", false),  // X_Pixel_Art
        ["Pointillism"] = ("pointillism painting by Seurat, the whole image made of tiny distinct dots of pure color, no text, no letters, no signature, no watermark", false),  // X_Pointillism
        ["Pop Art"] = ("pop art, bold black outlines, flat bright primary colors, Ben-Day halftone dots, 1960s pop art poster, no text, no letters, no signature, no watermark", false),  // X_Pop_Art
        ["Silhouette"] = ("pure black silhouette on a bright background, flat black shapes, no detail, no text, no letters, no signature, no watermark", false),  // X_Silhouette
        ["Soft Oil"] = ("classical oil painting on canvas with visible soft blended brush strokes and canvas texture, painterly, every object including vehicles painted with visible brushwork, not photorealistic, no text, no letters, no signature, no watermark", false),  // X2_Soft_Oil
        ["Stacked Papercut"] = ("A layered paper artwork made entirely of many colorful flat paper sheets stacked on top of each other like a topographic map, each layer a different color with shadow between every layer, filling the whole frame, nothing photographed.", true),  // X5_Stacked_Papercut
        ["Steampunk"] = ("steampunk style, brass gears and cogs, copper pipes, Victorian industrial machinery, steam, rivets, sepia and bronze tones, no text, no letters, no signature, no watermark", false),  // X_Steampunk
        ["Tribal"] = ("tribal art style, bold geometric patterns, ancestral motifs, earth tones, hand-painted ethnic patterns, carved wood and woven textures, no text, no letters, no signature, no watermark", false),  // X_Tribal
        ["Vintage Photo"] = ("aged vintage photograph, faded yellowed Kodak film, muted desaturated colors, warm sepia cast, heavy film grain, dust and scratches, worn old print, 1970s analog photo, no text, no letters, no signature, no watermark", false),  // X_Vintage_Photo
        ["Watercolor"] = ("watercolor painting, transparent washes of color bleeding together on white paper, loose wet brushwork, no text, no letters, no signature, no watermark", false),  // X_Watercolor
        ["Zentangle"] = ("zentangle ink drawing, intricate black and white repeating patterns, no text, no letters, no signature, no watermark", false),  // X_Zentangle
    };

    public static string Build(string engineId, string userPrompt, string style)
    {
        var prompt = userPrompt.Trim();
        if (style == "None" || prompt.Length == 0)
            return prompt;

        var table = engineId == Engines.ZImage.Id ? ZImage : Klein;
        if (!table.TryGetValue(style, out var entry))
            return prompt;

        var subject = prompt.TrimEnd('.', '!', '?', ' ');
        return entry.ArtworkFirst
            ? $"{entry.Text} The artwork depicts {subject}."
            : $"{subject}. {entry.Text}.";
    }
}

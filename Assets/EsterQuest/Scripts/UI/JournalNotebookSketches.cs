using TMPro;
using UnityEngine;

internal static class JournalNotebookSketches
{
    internal static void Draw(JournalNotebookView page, JournalSketch kind)
    {
        switch (kind)
        {
            case JournalSketch.CarboxylicAcid:
                page.DrawSketch(kind, 86, 247, 301, 182);
                page.Label("R", 113, 326, 40, 36, 28);
                page.Label("C", 178, 326, 40, 36, 28, alignment: TextAlignmentOptions.Top);
                page.Label("O", 257, 264, 40, 36, 28);
                page.Label("OH", 273, 368, 52, 36, 28);
                page.Label("Same carbon", 110, 403, 150, 26, 18, new Color32(145, 86, 56, 255));
                break;
            case JournalSketch.SalicylicAcid:
                page.DrawSketch(kind, 86, 247, 301, 182);
                page.Label("OH", 254, 260, 40, 36, 23, alignment: TextAlignmentOptions.Center);
                page.Label("C", 253, 355, 40, 36, 23, alignment: TextAlignmentOptions.Center);
                page.Label("O", 283, 307, 40, 36, 23, alignment: TextAlignmentOptions.Center);
                page.Label("OH", 308, 378, 40, 36, 23, alignment: TextAlignmentOptions.Center);
                page.Label("Arene ring", 111, 403, 127, 23, 18,
                    new Color32(119, 112, 88, 255), TextAlignmentOptions.Center);
                break;
        }
    }

    internal static void DrawHydroxylStructures(JournalNotebookView page)
    {
        page.Label("Ethanol", 93, 263, 170, 33, 24);
        // Crop to the chain bonds so the sketch remains visible while its answer is hidden.
        page.DrawSketch(JournalSketch.HydroxylComparison, 102, 265, 280, 68,
            new Rect(0f, 233f/301f, 280f/320f, 68f/301f));
        page.Label("CH3", 95, 312, 62, 33, 25, alignment: TextAlignmentOptions.Center);
        page.Label("CH2", 168, 312, 62, 33, 25, alignment: TextAlignmentOptions.Center);
        page.Label("OH", 241, 312, 47, 33, 25, alignment: TextAlignmentOptions.Center);

        page.Label("Phenol", 501, 264, 156, 31, 24);
        // Use the same arene drawing as the specimen page with just the hydroxyl bond.
        page.DrawSketch(JournalSketch.SalicylicAcid, 508, 284, 135, 143,
            new Rect(0f, 39f/182f, 135f/301f, 143f/182f));
        page.InkLine("Phenol bond", new[] { new Vector2(641, 340), new Vector2(685, 313) },
            JournalNotebookView.Ink, 2.3f);
        page.Label("OH", 680, 294, 48, 36, 25, alignment: TextAlignmentOptions.Center);
    }

    internal static bool TryDrawNamedEster(JournalNotebookView page, string id, int x, int y,
        out string scent)
    {
        (string acid, string alcohol, string note) = id switch
        {
            "disc_methyl_ethanoate" => ("CH3", "CH3", "Fruity"),
            "disc_ethyl_ethanoate" => ("CH3", "CH2CH3", "Fruity or sharp"),
            "disc_propyl_ethanoate" => ("CH3", "CH2CH2CH3", "Pear-like"),
            "disc_ethyl_propanoate" => ("CH3CH2", "CH2CH3", "Pineapple-like"),
            "disc_propyl_propanoate" => ("CH3CH2", "CH2CH2CH3", "Fruity"),
            "disc_methyl_benzoate" => ("C6H5", "CH3", "Floral and fruity"),
            "disc_ethyl_benzoate" => ("C6H5", "CH2CH3", "Floral and fruity"),
            "disc_benzyl_benzoate" => ("C6H5", "CH2C6H5", "Faint and sweet"),
            "disc_methyl_salicylate" => ("o-HO-C6H4", "CH3", "Wintergreen-like"),
            "disc_ethyl_salicylate" => ("o-HO-C6H4", "CH2CH3", "Spicy, wintergreen-like"),
            "disc_benzyl_salicylate" => ("o-HO-C6H4", "CH2C6H5", "Sweet and floral"),
            _ => (null, null, null)
        };
        scent = note;
        if (acid == null) return false;

        DrawEsterLinkage(page, x, y, acid, alcohol);
        return true;
    }

    internal static void DrawEsterLinkage(JournalNotebookView page, int x, int y,
        string acid = "R", string alcohol = "R'")
    {
        page.Label(acid, x-2, y+34, 91, 33, acid.Length > 2 ? 15 : 25,
            alignment: TextAlignmentOptions.Center, shrink: true);
        page.Label("C", x+94, y+34, 34, 33, 25, alignment: TextAlignmentOptions.Center);
        page.Label("O", x+94, y-4, 34, 29, 25, alignment: TextAlignmentOptions.Center);
        page.Label("O", x+146, y+34, 34, 33, 25, alignment: TextAlignmentOptions.Center);
        page.Label(alcohol, x+192, y+34, 100, 33, alcohol.Length > 2 ? 15 : 25,
            alignment: TextAlignmentOptions.Center, shrink: true);
        Bond(acid.Length > 2 ? 78 : 59, 49, 99, 49);
        Bond(124, 49, 151, 49);
        Bond(176, 49, alcohol.Length > 2 ? 199 : 225, 49);
        Bond(108, 21, 108, 39);
        Bond(114, 21, 114, 39);

        void Bond(int startX, int startY, int endX, int endY) =>
            page.InkLine("Ester bond", new[] { new Vector2(x+startX, y+startY), new Vector2(x+endX, y+endY) },
                JournalNotebookView.Ink, 2f);
    }

    internal static void DrawScentSketch(JournalNotebookView page, string compoundId, int x, int y)
    {
        string drawing;
        switch (compoundId)
        {
            case "disc_methyl_ethanoate":
                drawing = "Apple";
                Stroke((21, 15), (14, 12), (8, 14), (5, 20), (6, 30), (11, 38), (16, 41),
                    (22, 38), (29, 41), (35, 37), (39, 29), (39, 21), (36, 15), (30, 12), (21, 15));
                Stroke((22, 15), (22, 9), (19, 4));
                Stroke((22, 11), (27, 5), (34, 4), (30, 10), (22, 11));
                Stroke((10, 23), (12, 19), (15, 17));
                break;
            case "disc_ethyl_ethanoate":
                drawing = "Citrus slice";
                Stroke((3, 27), (30, 6), (37, 11), (41, 18), (41, 27), (37, 34),
                    (31, 39), (21, 41), (12, 37), (3, 27));
                Stroke((7, 25), (15, 34), (22, 37), (29, 35), (34, 31), (37, 25), (37, 19), (33, 13), (28, 9));
                Stroke((8, 25), (37, 23));
                Stroke((9, 26), (30, 35));
                Stroke((9, 26), (20, 36));
                break;
            case "disc_propyl_ethanoate":
                drawing = "Pear";
                Stroke((20, 11), (16, 14), (14, 22), (7, 29), (7, 36), (13, 41),
                    (23, 43), (33, 40), (38, 34), (36, 27), (29, 21), (27, 14), (24, 11), (20, 11));
                Stroke((22, 11), (22, 6), (25, 2));
                Stroke((23, 7), (30, 4), (37, 6), (31, 10), (23, 7));
                Stroke((12, 31), (13, 35), (17, 38));
                break;
            case "disc_ethyl_propanoate":
                drawing = "Pineapple";
                Stroke((13, 17), (8, 23), (7, 31), (9, 38), (15, 42), (24, 43),
                    (33, 40), (37, 33), (36, 25), (31, 17), (25, 15), (18, 15), (13, 17));
                Stroke((15, 16), (14, 10), (10, 5), (18, 8), (21, 13), (21, 3),
                    (24, 1), (26, 12), (31, 7), (38, 5), (32, 11), (30, 16));
                Stroke((10, 24), (27, 42));
                Stroke((17, 16), (36, 36));
                Stroke((26, 16), (37, 28));
                Stroke((9, 34), (26, 16));
                Stroke((15, 41), (34, 21));
                Stroke((25, 42), (37, 30));
                break;
            case "disc_propyl_propanoate":
                drawing = "Grapes";
                Stroke((21, 15), (21, 9), (26, 3), (31, 4));
                Stroke((21, 11), (16, 4), (8, 4), (12, 10), (21, 11));
                Stroke((17, 19), (14, 15), (8, 15), (5, 20), (7, 25), (13, 26), (17, 23));
                Stroke((16, 21), (19, 16), (24, 15), (29, 17), (30, 22), (26, 27), (20, 27), (16, 23), (16, 21));
                Stroke((29, 17), (35, 16), (39, 20), (38, 26), (33, 28), (28, 25));
                Stroke((13, 26), (11, 31), (14, 36), (19, 36), (22, 32), (20, 27));
                Stroke((26, 27), (31, 28), (33, 33), (30, 37), (24, 37), (21, 33));
                Stroke((17, 36), (18, 41), (23, 44), (28, 40), (28, 37));
                break;
            case "disc_methyl_benzoate":
                drawing = "Daisy";
                Stroke((15, 16), (16, 12), (21, 10), (25, 13), (26, 17), (23, 21), (18, 21), (15, 16));
                Stroke((16, 12), (13, 6), (16, 2), (21, 5), (22, 10), (25, 4), (31, 4),
                    (32, 8), (26, 13), (34, 12), (39, 16), (36, 21), (26, 17), (32, 23),
                    (31, 28), (26, 28), (22, 21), (22, 29), (17, 31), (14, 27), (17, 21),
                    (11, 25), (6, 23), (8, 18), (15, 16), (7, 14), (5, 9), (10, 7), (16, 12));
                Stroke((21, 30), (23, 36), (21, 43));
                Stroke((23, 37), (29, 32), (37, 31), (31, 38), (23, 39));
                break;
            case "disc_ethyl_benzoate":
                drawing = "Blossom and fruit";
                Stroke((15, 15), (8, 14), (4, 10), (6, 6), (11, 5), (15, 11), (16, 5), (21, 2),
                    (25, 6), (21, 13), (28, 10), (31, 13), (28, 18), (21, 18), (25, 23), (23, 28),
                    (18, 28), (16, 21), (13, 25), (7, 26), (4, 22), (8, 18), (15, 15));
                Stroke((14, 16), (17, 13), (21, 15), (21, 19), (17, 21), (14, 19), (14, 16));
                Stroke((24, 32), (28, 28), (35, 27), (40, 30), (43, 35), (40, 41), (33, 43), (27, 40), (24, 35), (24, 32));
                Stroke((33, 28), (35, 23), (41, 21), (39, 26), (33, 28));
                Stroke((28, 34), (31, 31));
                break;
            case "disc_benzyl_benzoate":
                drawing = "Resin and needles";
                Stroke((5, 40), (12, 30), (20, 19), (28, 8), (34, 3));
                Stroke((11, 31), (7, 20), (7, 13));
                Stroke((14, 27), (12, 15), (13, 7));
                Stroke((18, 22), (17, 11), (21, 3));
                Stroke((23, 15), (24, 8), (27, 3));
                Stroke((11, 32), (17, 28), (25, 25));
                Stroke((15, 25), (24, 23), (31, 19));
                Stroke((22, 18), (30, 15), (36, 10));
                Stroke((35, 24), (31, 31), (28, 37), (30, 41), (35, 44), (40, 42),
                    (43, 38), (40, 33), (35, 24));
                Stroke((31, 36), (32, 39), (35, 41));
                break;
            case "disc_methyl_salicylate":
                drawing = "Wintergreen sprig";
                Stroke((12, 42), (19, 33), (25, 23), (29, 14), (30, 5));
                Stroke((27, 18), (27, 11), (33, 5), (41, 3), (39, 11), (34, 17), (27, 18));
                Stroke((24, 24), (17, 22), (11, 17), (9, 8), (17, 11), (22, 16), (24, 24));
                Stroke((21, 27), (16, 21), (12, 16));
                Stroke((23, 28), (29, 24), (36, 23));
                Stroke((33, 24), (36, 20), (41, 21), (44, 25), (42, 29), (37, 30), (33, 27), (33, 24));
                Stroke((25, 30), (29, 27), (35, 30), (35, 35), (31, 38), (26, 36), (24, 33), (25, 30));
                Stroke((12, 27), (17, 27), (20, 31), (17, 36), (12, 36), (8, 32), (12, 27));
                break;
            case "disc_ethyl_salicylate":
                drawing = "Star anise";
                Stroke((22, 15), (22, 3), (26, 7), (28, 15), (39, 9), (39, 14), (34, 21),
                    (44, 25), (39, 28), (31, 29), (35, 40), (29, 38), (23, 32), (16, 43),
                    (14, 37), (15, 29), (3, 32), (6, 26), (13, 22), (4, 13), (10, 12), (19, 17), (22, 15));
                Stroke((23, 24), (24, 11));
                Stroke((23, 24), (33, 16));
                Stroke((23, 24), (37, 25));
                Stroke((23, 24), (30, 35));
                Stroke((23, 24), (17, 37));
                Stroke((23, 24), (10, 28));
                Stroke((23, 24), (11, 16));
                break;
            case "disc_benzyl_salicylate":
                drawing = "Bellflowers";
                Stroke((13, 43), (18, 35), (21, 26), (21, 16), (24, 8), (28, 5), (34, 7));
                Stroke((33, 7), (38, 9), (40, 15), (43, 19), (38, 19), (35, 22),
                    (32, 19), (27, 19), (30, 15), (30, 10), (33, 7));
                Stroke((21, 20), (16, 14), (11, 14), (8, 18));
                Stroke((8, 17), (12, 18), (15, 22), (19, 25), (13, 26), (9, 29), (6, 27),
                    (2, 27), (4, 23), (4, 19), (8, 17));
                Stroke((18, 36), (25, 29), (35, 27), (30, 34), (24, 38), (18, 37));
                break;
        }

        void Stroke(params (float x, float y)[] points) =>
            page.InkLine("Reference scent sketch: " + drawing,
                System.Array.ConvertAll(points, point => new Vector2(x + point.x, y + point.y)),
                JournalNotebookView.Green, 1.55f);
    }

    internal static void DrawCoolingBath(JournalNotebookView page, int x, int y, int width, int height) =>
        page.DrawSketch(JournalSketch.AspirinFiltration, x, y, width, height,
            new Rect(0f, 183f/301f, 144f/320f, 80f/301f));

    internal static void DrawFilter(JournalNotebookView page, int x, int y, int width, int height) =>
        page.DrawSketch(JournalSketch.AspirinFiltration, x, y, width, height,
            new Rect(0f, 0f, 128f/320f, 119f/301f));

    internal static void DrawEmptyFilter(JournalNotebookView page, int x, int y)
    {
        page.DrawSketch(JournalSketch.AspirinFiltration, x, y+66, 128, 50,
            new Rect(0f, 0f, 128f/320f, 50f/301f));
        page.InkLine("Empty funnel", new[]
        {
            new Vector2(x+12, y+2), new Vector2(x+63, y+54), new Vector2(x+63, y+65),
            new Vector2(x+76, y+65), new Vector2(x+76, y+54), new Vector2(x+125, y+2)
        }, JournalNotebookView.Ink, 2.5f);
        page.InkLine("Funnel rim", new[] { new Vector2(x+11, y+2), new Vector2(x+126, y+2) },
            JournalNotebookView.Ink, 2.5f);
        page.InkLine("Empty filter paper", new[]
        {
            new Vector2(x+24, y+13), new Vector2(x+69, y+38), new Vector2(x+113, y+13)
        }, new Color32(135, 103, 49, 255), 2f);
    }
}

using System.Collections.Generic;
using UnityEngine;

// one cover box: its footprint in grid cells and its height in world units
public struct CoverBox
{
    public RectInt rect;
    public float height;

    public CoverBox(RectInt rect, float height)
    {
        this.rect = rect;
        this.height = height;
    }
}

// box size options, in the inspector and the panel
// heights are a share of the wall height, so the boxes follow the wall height slider
[System.Serializable]
public class CoverSettings
{
    [Tooltip("Smallest and largest box side, in cells. Each side is picked separately, so boxes can be long.")]
    [Range(1, 4)] public int minWidth = 1;
    [Range(1, 4)] public int maxWidth = 3;

    [Tooltip("Low box height as a share of the wall height. At 3 unit walls, 0.33 is 1 unit: see over it, jump onto it.")]
    [Range(0.1f, 1f)] public float lowHeight = 1f / 3f;
    [Tooltip("Tall box height as a share of the wall height. At 3 unit walls, 0.67 is 2 units: blocks sight while standing.")]
    [Range(0.1f, 1f)] public float tallHeight = 2f / 3f;

    [Tooltip("Fewest and most boxes in each room. Bigger rooms get more within this range, and a room too small to fit them all gets fewer.")]
    [Range(0, 8)] public int minPerRoom = 1;
    [Range(0, 8)] public int maxPerRoom = 6;

    // keeps each pair in order, so the smallest is never bigger than the largest
    public void Validate()
    {
        maxWidth = Mathf.Max(maxWidth, minWidth);
        tallHeight = Mathf.Max(tallHeight, lowHeight);
        maxPerRoom = Mathf.Max(maxPerRoom, minPerRoom);
    }
}

// scatters small to medium boxes through the rooms to break up long sight lines
// spawns stay clear (the player starts there), and every box keeps a walkable gap from walls,
// doorways and other boxes, so no route through the map is ever blocked
// placement comes from the layout's seed, so a seed always gets the same boxes
public static class CoverBoxes
{
    // open floor kept around every box: from the walls, from doorways and from other boxes
    // one cell is wide enough for the player capsule (0.7 across) to walk through, and most rooms are only 5 to 9 cells wide
    const int Gap = 1;

    // roughly one box per this many room cells, kept within the per room range
    const int CellsPerBox = 30;

    public static List<CoverBox> Place(MapPlan plan, int corridorWidth, float wallHeight, CoverSettings size)
    {
        var boxes = new List<CoverBox>();
        var layout = plan?.layout;
        if (layout == null) return boxes;

        // its own rng off the layout seed, so boxes never shift the layout or the surface picks
        var rng = new System.Random(unchecked(layout.seed ^ 0x2C0BE5));
        for (int r = 0; r < layout.rooms.Count; r++)
        {
            var role = plan.roles != null ? plan.roles[r] : RoomRole.None;
            if (role == RoomRole.AttackerSpawn || role == RoomRole.DefenderSpawn) continue;
            PlaceInRoom(layout, r, corridorWidth, wallHeight, size, rng, boxes);
        }
        return boxes;
    }

    static void PlaceInRoom(BSPLayout layout, int room, int corridorWidth, float wallHeight, CoverSettings size,
        System.Random rng, List<CoverBox> boxes)
    {
        // rooms are solid floor, so anywhere inside the wall gap is fair game
        var rect = layout.rooms[room];
        var inner = Grow(rect, -Gap);
        if (inner.width < 1 || inner.height < 1) return;

        // areas no new box may touch: this room's doorways, then every box placed so far, each grown by the gap
        var taken = new List<RectInt>();
        foreach (var door in layout.doors)
            if (door.room == room) taken.Add(Grow(new RectInt(door.cell, new Vector2Int(corridorWidth, corridorWidth)), Gap));

        // a fixed number of tries, so crowded rooms just end up with fewer boxes
        int target = Mathf.Clamp(rect.width * rect.height / CellsPerBox, size.minPerRoom, size.maxPerRoom);
        for (int attempt = 0, placed = 0; attempt < target * 12 && placed < target; attempt++)
        {
            // each side anywhere in the width range, and half the boxes low, half tall
            int w = rng.Next(size.minWidth, size.maxWidth + 1);
            int h = rng.Next(size.minWidth, size.maxWidth + 1);
            float height = wallHeight * (rng.NextDouble() < 0.5 ? size.lowHeight : size.tallHeight);
            if (w > inner.width || h > inner.height) continue;

            var box = new RectInt(rng.Next(inner.xMin, inner.xMax - w + 1), rng.Next(inner.yMin, inner.yMax - h + 1), w, h);
            if (taken.Exists(t => t.Overlaps(box))) continue;
            boxes.Add(new CoverBox(box, height));
            taken.Add(Grow(box, Gap));
            placed++;
        }
    }

    // a negative amount shrinks it
    static RectInt Grow(RectInt r, int by) => new RectInt(r.xMin - by, r.yMin - by, r.width + by * 2, r.height + by * 2);
}

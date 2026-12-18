namespace TuneCartASP.Models;

public sealed class StudioShowcaseViewModel
{
    public StudioRoom Room { get; init; } = new();
    public string ImagePath { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;
    public IReadOnlyList<string> Equipment { get; init; } = [];
    public string TownName { get; init; } = "Calapan City";
    public string TownSlug { get; init; } = "calapan-city";
}

public static class StudioShowcaseFactory
{
    private static readonly Dictionary<string, IReadOnlyList<string>> EquipmentByRoomName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Rambutan Jam Band Rehearsal and Recording Studio"] = ["Rehearsal Space", "Hourly Sessions", "Calapan City"],
        ["Soundcore Music Center"] = ["Recording Room", "Vocal Tracking", "Calapan City"],
        ["Studio C — Band Rehearsal Loft"] = ["Drum Kit", "Guitar Amps", "PA System"],
        ["Studio D — Vocal & Podcast Booth"] = ["Iso Booths", "Condenser Mic", "Headphone Mix"],
        ["Kuya Toby's Recording Studio"] = ["Yamaha C6", "Stereo Mics", "Natural Room Sound"],
        ["Studio F — Drum & Amp Isolation Room"] = ["Drum Kit", "Amp Isolation", "Iso Booths"]
    };

    public static IReadOnlyList<StudioShowcaseViewModel> Create(IReadOnlyList<StudioRoom> rooms)
    {
        return rooms
            .Take(6)
            .Select((room, index) => new StudioShowcaseViewModel
            {
                Room = room,
                ImagePath = GetImagePath(room, index),
                Subtitle = string.IsNullOrWhiteSpace(room.Description)
                    ? "Studio booking in Calapan City"
                    : $"{room.Description} · Calapan City",
                Equipment = EquipmentByRoomName.TryGetValue(room.Name, out var equipment)
                    ? equipment
                    : ["Studio Room", "Hourly Sessions", "Calapan City"]
            })
            .ToList();
    }

    private static string GetImagePath(StudioRoom room, int index)
    {
        if (string.IsNullOrWhiteSpace(room.ImagePath))
        {
            return index < StudioImageCatalog.PrimaryImagePaths.Count
                ? StudioImageCatalog.PrimaryImagePaths[index]
                : StudioImageCatalog.Studio1Primary;
        }

        if (string.Equals(room.ImagePath, "/images/studio1.png", StringComparison.OrdinalIgnoreCase))
        {
            return StudioImageCatalog.Studio1Primary;
        }

        return string.Equals(room.ImagePath, "/images/studio2.png", StringComparison.OrdinalIgnoreCase)
            ? StudioImageCatalog.Studio2Primary
            : room.ImagePath;
    }
}

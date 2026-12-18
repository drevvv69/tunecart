namespace TuneCartASP.Models;

public static class StudioImageCatalog
{
    public const string Studio1Primary = "/images/studio1.jpg";
    public const string Studio2Primary = "/images/studio2.jpg";
    public const string Studio3Primary = "/images/studio3.png";
    public const string Studio4Primary = "/images/studio4.png";
    public const string Studio5Primary = "/images/studio5.jpg";
    public const string Studio5Cover = "/images/studio5.1.jpg";
    public const string Studio6Primary = "/images/studio6.png";

    public static IReadOnlyList<string> PrimaryImagePaths { get; } = Array.AsReadOnly(new[]
    {
        Studio1Primary,
        Studio2Primary,
        Studio3Primary,
        Studio4Primary,
        Studio5Primary,
        Studio6Primary
    });
}

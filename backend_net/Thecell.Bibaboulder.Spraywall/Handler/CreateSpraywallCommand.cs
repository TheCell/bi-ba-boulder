using Thecell.Bibaboulder.Common.Commands;

namespace Thecell.Bibaboulder.Indoor.Handler;

public class CreateSpraywallCommand : CreateCommand
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public string? PreviewImageUri { get; set; }
    public required string UvMap { get; set; }
    public required string SpraywallModel { get; set; }
}

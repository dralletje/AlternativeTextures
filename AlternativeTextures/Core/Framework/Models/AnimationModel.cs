using Newtonsoft.Json;

namespace AlternativeTextures.Framework.Models;

/// One step of an animation in texture.json
public record AnimationModel
{
    [JsonProperty(Required = Required.Always)]
    public required int Frame { get; set; }

    /// In milliseconds
    public int Duration { get; set; } = 1000;

    public FrameType Type { get; set; } = FrameType.Default;
}

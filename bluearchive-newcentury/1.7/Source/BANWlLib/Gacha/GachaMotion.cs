using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace BANWlLib.mainUI.Gaka;

//原包的导演场次，节点编号按预制体深度优先顺序保存。
internal sealed record GachaMotion(float Duration, int Target, float Volume, GachaMotion.Sequence[] Sequences)
{
    //卡框子导演按卡位和星级选择，主导演及开场光环不占卡位。
    internal sealed record Sequence(int Node, int Slot, int Rank, Track[] Tracks, Control[] Controls, Cue[] Audio);

    //变换曲线以三维向量或四元数保存，其它曲线每帧一个分量。
    internal sealed record Track(int Node, string Kind, int Component, int Start, float[] Values);

    //控制轨道在给定的时间区间激活特效对象。
    internal sealed record Control(int Node, float Start, float End);

    //保留音效的实际引用、触发时间、音高和音量。
    internal sealed record Cue(string Name, float Start, float Volume, float Pitch);

    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    //在界面加载阶段一次解压并解析指定场次。
    internal static GachaMotion Read(string directory, string stage)
    {
        using var file = File.OpenRead(Path.Combine(directory, "Motion", stage + ".json.gz"));
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        return JsonSerializer.Deserialize<GachaMotion>(gzip, Options)
            ?? throw new InvalidDataException("抽卡时间轴为空：" + stage);
    }
}

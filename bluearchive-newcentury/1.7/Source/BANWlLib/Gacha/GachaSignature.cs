using System.Collections.Generic;
using RimUnity;

namespace BANWlLib.mainUI.Gaka;

//沿用原始纸面碰撞范围、签名间隔和笔触模板，笔迹保存为信封局部坐标。
internal sealed class GachaSignature
{
    //签名预制体上的范围、笔尖最小距离和多笔输入参数。
    internal sealed record Settings(float HalfWidth, float HalfHeight, float Center, float Spacing,
        float Timeout, float Interval, int Limit, float Delay);

    private readonly Settings settings;
    private readonly Camera camera;
    private readonly Transform paper;
    private readonly Transform destination;
    private readonly GameObject template;
    private readonly List<LineRenderer> strokes = new();
    private LineRenderer line;
    private Transform tip;
    private Vector3 offset;
    private Vector3 last;
    private bool pressed;
    private float started;
    private float released;
    private float finished = -1;

    //两个镜头使用同一纸面坐标，确认后可直接转移笔迹。
    internal GachaSignature(GachaStage wait, GachaStage confirm, bool ssr)
    {
        const string path = "Cam/Envelope/Envelope (1)/";
        camera = wait.Camera;
        paper = wait.Root.transform.Find(path + "SignPaperCollider");
        destination = confirm.Root.transform.Find(path + (ssr ? "SignParentSSR" : "SignParentNormal"));
        template = GachaAssets.Stroke;
        settings = GachaAssets.Signature;
    }

    //单击直接确认，拖写时允许原定的多笔间隔，最后一笔结束后短暂停留。
    internal bool Update(bool clicked)
    {
        float now = Time.unscaledTime;
        if (finished >= 0) return now - finished >= settings.Delay;
        if (Input.GetMouseButtonDown(0) && strokes.Count < settings.Limit)
            pressed = Point(out last);
        if (pressed && Input.GetMouseButton(0) && Point(out var point) &&
            (point - last).sqrMagnitude >= settings.Spacing * settings.Spacing)
        {
            if (line == null) BeginStroke(now);
            line.positionCount++;
            line.SetPosition(line.positionCount - 1, point);
            tip.localPosition = point + offset;
            last = point;
        }
        if (pressed && !Input.GetMouseButton(0))
        {
            pressed = false;
            released = now;
            if (line != null)
            {
                tip.gameObject.SetActive(false);
                line = null;
            }
        }
        if (strokes.Count == 0) return clicked;
        if (now - started >= settings.Timeout || (!pressed &&
            (strokes.Count == settings.Limit || now - released >= settings.Interval)))
        {
            finished = now;
            tip.gameObject.SetActive(false);
        }
        return false;
    }

    //镜头射线与局部 XZ 纸面求交，纸张上下浮动时仍跟随笔尖。
    private bool Point(out Vector3 point)
    {
        var mouse = Input.mousePosition;
        Ray ray = camera.ScreenPointToRay(new Vector3(mouse.x, mouse.y, 0));
        Vector3 origin = paper.InverseTransformPoint(ray.origin);
        Vector3 direction = paper.InverseTransformVector(ray.direction);
        point = origin - direction * (origin.y / direction.y);
        return Mathf.Abs(point.x) <= settings.HalfWidth && Mathf.Abs(point.z - settings.Center) <= settings.HalfHeight;
    }

    //每笔各自拥有宽度曲线与笔尖发光，抬笔时保留线条。
    private void BeginStroke(float now)
    {
        if (strokes.Count == 0) started = now;
        GameObject stroke = Object.Instantiate(template, paper, false);
        line = stroke.GetComponent<LineRenderer>();
        line.positionCount = 1;
        line.SetPosition(0, last);
        strokes.Add(line);
        tip = stroke.transform.GetChild(0);
        offset = tip.localPosition;
        stroke.SetActive(true);
    }

    //确认镜头开始翻转前将所有笔迹挂到下一个信封。
    internal void Transfer()
    {
        foreach (var stroke in strokes) stroke.transform.SetParent(destination, false);
    }
}

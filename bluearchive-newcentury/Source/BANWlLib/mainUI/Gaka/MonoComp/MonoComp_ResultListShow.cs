using Engine = RimUnity;
using BANWlLib.DamageFontSystem.Setting;
using BANWlLib.Tool;
using RimUnity.Tweening;
using System.Collections;
using System.Collections.Generic;
using RimUnity;
using RimUnity.UI;
using Verse;

namespace BANWlLib.mainUI.Gaka.MonoComp
{
    //展示抽卡结果卡片及首获、重复奖励，头像引用随实际显示状态释放。
    public class MonoComp_ResultListShow : MonoBehaviour
    {
        public gacaData gacaData;
        private GameObject frame;
        private GachaCardGraphic card;
        private GachaCardGraphic edge;
        private Image avatar;
        private string rarity;
        public GameObject CharacteShow;
        public GameObject ItemShow;
        public Dictionary<Warehouse.WarehouseItemDef, int> goodThings = new();
        //初始化抽卡结果卡片并启动展示动画。
        void Start()
        {
            rarity = gacaData.starNum switch { 3 => "SSR", 2 => "SR", _ => "R" };
            var back = (RectTransform)transform.Find("back");
            avatar = GachaCardGraphic.Layout(back);
            CharacteShow = back.Find("CharacteShow").gameObject;
            ItemShow = back.Find("ItemShow").gameObject;
            card = GachaCardGraphic.Attach(back, "Back/" + rarity);
            GachaCardGraphic.Attach(back.Find("CharacteShow/StarShow"), "Label/" + rarity);
            GachaCardGraphic.Attach(back.Find("new"), "New");
            if (gacaData.starNum >= 2)
            {
                edge = GachaCardGraphic.Attach(back, "Edge/" + rarity);
                edge.enabled = false;
                if (DamageFontMod.settings.enableBurstParticle)
                {
                    GameObject template = gacaData.starNum == 3 ? GakaMapData.ssrFrame : GakaMapData.srFrame;
                    frame = Instantiate(template, back, false);
                }
            }
            GetComponentInParent<BANWlLib.mainUI.Initialization.BAGachaRenderOrder>().ConfigureResult(gameObject);
            if (gacaData.RewardItems is { } rewards) goodThings.AddRange(rewards);
            StartCoroutine(showStudnt());
            if (goodThings.Count > 0)
            {
                StartCoroutine(IterateForever());
            }
        }
        //循环展示本次实际发放的首获或重复道具奖励。
        IEnumerator IterateForever()
        {
            yield return new WaitForSecondsRealtime(2f);

            while (true)
            {
                if (goodThings.Count == 0)
                {
                    yield return null;
                    continue;
                }
                ItemShow.SetActive(true);
                CharacteShow.SetActive(false);

                foreach (var entry in goodThings)
                {
                    var item = entry.Key;
                    int count = entry.Value;

                    var icon = ItemShow.transform.Find("ItemIcon").GetComponent<Image>();
                    icon.transform.localScale = Vector3.zero;
                    Images.BAUIImageCache.SetImage(icon, item.iconPath);
                    ItemShow.transform.Find("ItemCont").GetComponent<Engine.UI.Text>().text = "X" + count;

                    //奖励数量和卡框保持固定，只缩放图标。
                    icon.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack).SetUpdate(true)
                        .SetLink(gameObject, LinkBehaviour.KillOnDisable);

                    //等待一段时间让玩家看清
                    yield return new WaitForSecondsRealtime(1f);
                }
                ItemShow.SetActive(false);
                CharacteShow.SetActive(true);

                //头像在遮罩内缩放，星级条和斜边保持对齐。
                avatar.transform.localScale = Vector3.zero;
                avatar.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack).SetUpdate(true)
                    .SetLink(gameObject, LinkBehaviour.KillOnDisable);

                //人物停留时间
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        //播放卡牌翻转并在头像显示时绑定资源路径。
        IEnumerator showStudnt()
        {
            yield return new WaitForSecondsRealtime(0.1f);
            Sequence cardSeq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            cardSeq.Append(card.transform.DOLocalRotate(new Vector3(0, 90, 0), 0.2f).SetEase(Ease.Linear));
            cardSeq.AppendCallback(() =>
            {
                card.Show("Front/" + rarity);
                card.transform.localRotation = Quaternion.Euler(0, -90, 0);
                CharacteShow.SetActive(true);
                Images.BAUIImageCache.SetPooledImage(avatar, gacaData.AvatarPath);
                if (edge != null) edge.enabled = true;
            });
            cardSeq.Append(card.transform.DOLocalRotate(new Vector3(0, 0, 0), 0.2f).SetEase(Ease.Linear));
            cardSeq.AppendCallback(() =>
            {
                frame?.SetActive(true);
                if (gacaData.starNum == 3)
                {
                    //原卡框的透明度在半透明与高亮之间往复变化。
                    edge.color = new Color(1, 1, 1, .5f);
                    edge.DOFade(.9f, 1).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.Linear)
                        .SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
                }
                if (gacaData.isNew)
                {
                    Transform newTagTransform = this.transform.Find("back/new");
                    newTagTransform.gameObject.SetActive(true);
                    newTagTransform.localScale = Vector3.one;
                    newTagTransform.DOScale(1.1f, 0.8f).SetUpdate(true)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetEase(Ease.InOutSine)
                        .SetLink(gameObject, LinkBehaviour.KillOnDisable);
                }
            });
        }
    }
}

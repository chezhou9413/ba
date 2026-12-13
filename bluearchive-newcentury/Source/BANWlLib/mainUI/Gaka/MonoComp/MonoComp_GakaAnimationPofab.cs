using Engine = RimUnity;
using AssetBundle = BANWlLib.RimUnityMigration.BAUiAssets;
using BANWlLib.BANWGamecomp;
using BANWlLib.DamageFontSystem.Setting;
using BANWlLib.uicreater.tool;
using BANWlLib.Warehouse;
using RimUnity.Tweening;
using MyCoolMusicMod.MyCoolMusicMod;
using newpro;
using System.Collections;
using System.Linq;
using RimUnity;
using RimUnity.UI;
using RimUnity.Video;
using Verse;

namespace BANWlLib.mainUI.Gaka.MonoComp
{
    //驱动抽卡过场与结果页，资源和事件在扣费前准备。
    public class MonoComp_GakaAnimationPofab : MonoBehaviour
    {
        public Image Flash2;
        public GameObject clip2;
        public Image Card;
        public Button showEnd;

        public GameObject Clip35;
        public GameObject Clip55;

        //视频组件。
        public GameObject Clip1;
        public VideoPlayer videoPlayer;
        private AudioSource introAudio;

        //开场计时结束和双击跳过共用同一个视频交接点。
        private const float IntroDuration = 6f;
        private float lastSkipTime = -1f;
        private Tween introTimer;
        private Sequence flashSequence;
        private Sequence resultTransitionSequence;

        //缓存组件引用。
        private GameObject redStart;
        private GameObject blueStart;
        private GameObject redLoop;
        private GameObject blueLoop;
        private GameObject redShan;
        private GameObject blueShan;
        private GameObject redShow;
        private GameObject blueShow;
        private GameObject cardTree;
        private GameObject cardOne;
        private Image clip45Image;
        private Transform danTransform;
        private Transform danTransform55;
        private Transform tenContentTransform;
        private Transform tenResContentTransform;

        private int drawCost;
        private Button tryAgainButton;
        private Engine.UI.Text tryAgainText;

        //再次抽卡只能从结果页触发，过场期间不会重复结算。
        public bool IsShowingResults => Clip55.activeInHierarchy;

        //同步解析必需控件与事件，让预制体不匹配在扣费前暴露。
        public void Initialize(bool tenGacha)
        {
            Flash2 = transform.Find("Clip25").GetComponent<Image>();
            clip2 = transform.Find("Clip2").gameObject;
            Card = transform.Find("Clip2/Card").GetComponent<Image>();
            showEnd = transform.Find("Clip2/showEnd").GetComponent<Button>();
            ConfigureRevealInput();
            Clip35 = transform.Find("Clip35").gameObject;
            Clip55 = transform.Find("Clip55").gameObject;
            showEnd.interactable = false;
            Clip1 = transform.Find("Clip1").gameObject;
            videoPlayer = Clip1.GetComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            //开场用 VP8 避开 Vulkan H.264 解码器，Waylith 的 WebM 播放器只处理画面。
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            introAudio = Clip1.AddComponent<AudioSource>();
            introAudio.playOnAwake = false;
            videoPlayer.sendFrameReadyEvents = true;
            videoPlayer.frameReady += PlayIntroAudio;
            videoPlayer.errorReceived += OnVideoError;
            CacheChildReferences();
            drawCost = tenGacha ? 1200 : 120;
            tryAgainButton = Clip55.transform.Find("TryAgainButtom").GetComponent<Button>();
            //结果页尚未激活，扣费前也要取得并确认按钮的文字控件。
            tryAgainText = tryAgainButton.GetComponentInChildren<Engine.UI.Text>(true)
                ?? throw new System.InvalidOperationException("抽卡预制体缺少 Clip55/TryAgainButtom 的文字控件。");
            tryAgainButton.onClick.AddListener(() =>
            {
                LoopBGMManager.playEffAudio("鼠标点击音效");
                Gakalord.TryStartDraw(tenGacha);
            });
            Clip55.transform.Find("BackButtom").GetComponent<Button>().onClick.AddListener(() =>
            {
                LoopBGMManager.playEffAudio("鼠标点击音效");
                Gakalord.CloseAnimation(this);
            });
            SetAlpha(Flash2, 0);
        }

        //签字页的透明按钮铺满整页，纸张上的装饰图像不拦截点击。
        private void ConfigureRevealInput()
        {
            RectTransform trigger = (RectTransform)showEnd.transform;
            trigger.anchorMin = Vector2.zero;
            trigger.anchorMax = Vector2.one;
            trigger.offsetMin = Vector2.zero;
            trigger.offsetMax = Vector2.zero;
            trigger.SetAsLastSibling();
            foreach (Engine.UI.Graphic graphic in Card.GetComponentsInChildren<Engine.UI.Graphic>(true))
                graphic.raycastTarget = false;
        }

        //结算后读取实际余额和招募点数，再启动过场时钟。
        private void Start()
        {
            try
            {
                Gamecomp_gakaAction gamecomp = Current.Game.GetComponent<Gamecomp_gakaAction>();
                transform.Find("Clip55/poit/poit_cont").GetComponent<Engine.UI.Text>().text = gamecomp.gacaPoit.ToString();
                int current = WarehouseStock.Current.StoneBalance;
                bool canAfford = (Prefs.DevMode && DebugSettings.godMode) || current >= drawCost;
                tryAgainButton.interactable = canAfford;
                if (!canAfford)
                {
                    tryAgainText.text = $"青辉石不足 ({current:N0}/{drawCost:N0})";
                    tryAgainText.color = Color.gray;
                }
                //过场和结果页覆盖卡池预览，暂停底层播放直到最后一次展示结束。
                GakaMapData.preview.Pause();
                introTimer = DOVirtual.DelayedCall(IntroDuration, OnVideoEnd)
                    .SetLink(gameObject, LinkBehaviour.KillOnDisable);
                videoPlayer.Play();
            }
            catch (System.Exception error)
            {
                Gakalord.AbortPresentation(this, error);
            }
        }

        //缓存各阶段的粒子、闪光和卡片容器。
        private void CacheChildReferences()
        {
            Transform clip2T = clip2.transform;
            redStart = clip2T.Find("Red_Start")?.gameObject;
            blueStart = clip2T.Find("Blue_Start")?.gameObject;
            redLoop = clip2T.Find("Red_Loop")?.gameObject;
            blueLoop = clip2T.Find("Blue_Loop")?.gameObject;
            redShan = clip2T.Find("Red_Shan")?.gameObject;
            blueShan = clip2T.Find("Blue_Shan")?.gameObject;
            cardTree = clip2T.Find("Card/tree")?.gameObject;
            cardOne = clip2T.Find("Card/one")?.gameObject;

            if (Clip35 != null)
            {
                redShow = Clip35.transform.Find("Red_Show")?.gameObject;
                blueShow = Clip35.transform.Find("Blue_Shou")?.gameObject;
                clip45Image = Clip35.transform.Find("Clip45")?.GetComponent<Image>()
                    ?? throw new System.InvalidOperationException("抽卡预制体缺少结果转场图像 Clip35/Clip45。");
                danTransform = Clip35.transform.Find("dan");
                tenContentTransform = Clip35.transform.Find("ten/Content");
            }

            if (Clip55 != null)
            {
                danTransform55 = Clip55.transform.Find("dan");
                tenResContentTransform = Clip55.transform.Find("ten/Content");
            }
        }

        //首次出画和跳转后的第一帧按实际视频时间起音，避免解码准备期间提前播放。
        private void PlayIntroAudio(VideoPlayer source, long frame)
        {
            source.sendFrameReadyEvents = false;
            if (!LoopBGMManager.TryGetEffect("抽卡开场", out var clip)) return;
            try
            {
                introAudio.clip = clip;
                introAudio.volume = Prefs.VolumeGame;
                introAudio.Play();
                introAudio.time = (float)source.time;
            }
            catch (System.InvalidOperationException error)
            {
                Log.Warning($"[抽卡UI] 开场原声播放失败，继续展示本次招募结果。{error}");
            }
        }

        //双击鼠标左键或连按两次 Esc 只跳过开场，签名、翻牌和结果页不响应 Esc。
        private void Update()
        {
            if (introTimer == null) return;
            if (!Input.GetKeyDown(global::UnityEngine.KeyCode.Escape) && !Input.GetMouseButtonDown(0)) return;

            float now = Time.time;
            if (now - lastSkipTime <= 0.3f)
            {
                introAudio.Stop();
                videoPlayer.sendFrameReadyEvents = true;
                videoPlayer.time = IntroDuration;
                OnVideoEnd();
            }
            lastSkipTime = now;
        }

        //开场只结束一次，白幕完全遮住视频后再播放签名入场。
        private void OnVideoEnd()
        {
            if (introTimer == null) return;
            introTimer.Kill();
            introTimer = null;
            FadeToWhite(Flash2, 2f).OnComplete(() => StartCoroutine(RunStage(ActivateClip2AndSetup())));
        }

        //视频解码失败时仍展示已结算的卡片。
        private void OnVideoError(VideoPlayer source, string message)
        {
            introAudio.Stop();
            Log.Warning($"[抽卡UI] 开场视频播放失败，继续展示本次招募结果。{message}");
            OnVideoEnd();
        }

        //协程跨帧后已离开启动时的异常处理，创建卡面失败也要释放返回锁。
        private IEnumerator RunStage(IEnumerator stage)
        {
            while (true)
            {
                try
                {
                    if (!stage.MoveNext()) yield break;
                }
                catch (System.Exception error)
                {
                    Gakalord.AbortPresentation(this, error);
                    yield break;
                }
                yield return stage.Current;
            }
        }

        //分帧激活卡片场景，闪光覆盖完成后释放开场视频。
        private IEnumerator ActivateClip2AndSetup()
        {
            //先激活下一幕，白幕在布局准备期间保持完全不透明。
            Card.transform.localScale = Vector3.one * 1.5f;
            Card.transform.localRotation = Quaternion.Euler(0, 0, -10);
            clip2.SetActive(true);
            Card.gameObject.SetActive(false);
            showEnd.gameObject.SetActive(false);

            yield return null; //等待下一幕完成首帧布局。

            //隐藏视频节点时播放器会自行结束解码。
            Clip1.SetActive(false);
            FadeOutFlash(Flash2, 1f);

            //下一帧再激活循环粒子。
            if (DamageFontMod.settings.enableBurstParticle)
            {
                if (GakaMapData.isP3)
                {
                    if (redLoop != null) redLoop.SetActive(true);
                }
                else
                {
                    if (blueLoop != null) blueLoop.SetActive(true);
                }
            }

            //延迟播放与当前过场绑定，关闭或读档时不再访问旧控件。
            DOVirtual.DelayedCall(0.3f, () =>
            {
                if (GakaMapData.isP3)
                {
                    if (DamageFontMod.settings.enableBurstParticle)
                    {
                        if (redStart != null) redStart.SetActive(true);
                    }
                    if (cardTree != null) cardTree.SetActive(true);
                }
                else
                {
                    if (DamageFontMod.settings.enableBurstParticle)
                    {
                        if (blueStart != null) blueStart.SetActive(true);
                    }
                    if (cardOne != null) cardOne.SetActive(true);
                }
            }).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            showEnd.onClick.AddListener(() =>
            {
                if (DamageFontMod.settings.enableBurstParticle)
                {
                    if (GakaMapData.isP3)
                    {
                        if (redShan != null) redShan.SetActive(true);
                    }
                    else
                    {
                        if (blueShan != null) blueShan.SetActive(true);
                    }
                }
                LoopBGMManager.playEffAudio("抽卡音频");
                if (cardTree != null) cardTree.SetActive(false);
                if (cardOne != null) cardOne.SetActive(false);
                showEnd.interactable = false;
                Card.sprite = GakaMapData.cardZheng;
                Vector3 scaleSmall = Vector3.one * 0.8f;
                Vector3 scaleBig = scaleSmall * 3f;
                float flipSpeed = 0.7f;
                Sequence cardSeq = PresentationSequence();
                cardSeq.Append(Card.transform.DOScale(scaleSmall, 0.4f).SetEase(Ease.OutQuad));
                cardSeq.Join(Card.transform.DOLocalRotate(new Vector3(0, 0, 0), 0.4f).SetEase(Ease.OutQuad));
                cardSeq.Append(Card.transform.DOLocalRotate(new Vector3(0, 90, 0), flipSpeed).SetEase(Ease.Linear));
                cardSeq.AppendCallback(() =>
                {
                    //保持白幕到下一幕就绪，不在两次闪光之间提前淡出。
                    FadeToWhite(Flash2, 0.5f);
                    Card.sprite = GakaMapData.cardFan;
                    Card.transform.localRotation = Quaternion.Euler(0, -90, 0);
                });
                cardSeq.Append(Card.transform.DOLocalRotate(new Vector3(0, 0, 0), flipSpeed).SetEase(Ease.Linear));
                cardSeq.Join(Card.transform.DOScale(scaleBig, flipSpeed).SetEase(Ease.OutCubic));
                cardSeq.Join(Card.transform.DOLocalMoveY(-700f, flipSpeed).SetEase(Ease.OutCubic));
                cardSeq.AppendCallback(() =>
                {
                    //低帧率可能跨过淡入时段，换景前明确保持白幕全不透明。
                    SetAlpha(Flash2, 1f);
                    Clip35.SetActive(true);
                    clip2.SetActive(false);
                    //只让底板承接白幕，退场后才启动可见动画。
                    FadeOutFlash(Flash2, 0.15f, () => StartCoroutine(RunStage(RevealCards())));
                });
            });
            DOVirtual.DelayedCall(0.5f, () =>
            {
                Card.gameObject.SetActive(true);
                showEnd.gameObject.SetActive(true);
                float animDuration = 0.5f;
                Sequence cardSeq = PresentationSequence();
                cardSeq.Append(Card.transform.DOScale(Vector3.one, animDuration).SetEase(Ease.OutBack));
                cardSeq.Join(Card.transform.DOLocalRotate(new Vector3(0, 0, 0), animDuration).SetEase(Ease.OutQuad));
                cardSeq.Append(Card.transform.DOLocalRotate(new Vector3(30, 0, 0), animDuration).SetEase(Ease.OutQuad));
                if (GakaMapData.isP3)
                {
                    if (cardTree != null) cardTree.SetActive(true);
                }
                else
                {
                    if (cardOne != null) cardOne.SetActive(true);
                }
            }).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            //先显示签名页再开放操作，卡顿跨过两个时点时键盘也能选中按钮。
            DOVirtual.DelayedCall(0.7f, () =>
            {
                showEnd.interactable = true;
                showEnd.Select();
            }).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        //单抽和十连共用一次展示流程，所有结果就绪后才切换页面。
        private IEnumerator RevealCards()
        {
            if (DamageFontMod.settings.enableBurstParticle)
            {
                if (GakaMapData.isP3)
                {
                    if (redShow != null) redShow.SetActive(true);
                }
                else
                {
                    if (blueShow != null) blueShow.SetActive(true);
                }
            }
            bool ten = GakaMapData.tenGacha;
            Transform cards = ten ? tenContentTransform : danTransform;
            Transform results = ten ? tenResContentTransform : danTransform55;
            foreach (gacaData data in GakaMapData.gacaDatas)
            {
                var card = Instantiate(GakaMapData.showGaList, cards, false).AddComponent<MonoComp_CardshowList>();
                card.gacaData = data;
                if (ten)
                {
                    card.TargetSize = 1.2f;
                    card.initSize = 4;
                    card.offset = Vector2.zero;
                    yield return null;
                }
                var result = Instantiate(GakaMapData.ResultList, results, false).AddComponent<MonoComp_ResultListShow>();
                result.gacaData = data;
                if (ten) yield return new WaitForSecondsRealtime(0.1f);
            }

            //将淡出层移出即将销毁的卡面容器。
            yield return new WaitForSecondsRealtime(1f);
            clip45Image.transform.SetParent(transform, false);
            PlayWhiteInBlackOut(clip45Image, 0.5f, 0.4f, () =>
            {
                Clip55.SetActive(true);
                Destroy(Clip35);
            });
        }

        //过场沿用视频和延迟回调的实时时钟，暂停游戏时也能完成换景。
        private Sequence PresentationSequence() =>
            DOTween.Sequence().SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);

        //替换根序列并保留当前透明度，让连续白幕从上一段自然接续。
        private Sequence FadeToWhite(Image image, float duration)
        {
            flashSequence?.Kill();
            image.gameObject.SetActive(true);
            flashSequence = PresentationSequence();
            flashSequence.Append(image.DOFade(1f, duration).SetEase(Ease.OutQuad));
            return flashSequence;
        }

        //白幕完全退场后再通知调用方启动需要完整展示的动画。
        private void FadeOutFlash(Image image, float duration, System.Action onRevealed = null)
        {
            flashSequence?.Kill();
            flashSequence = PresentationSequence();
            flashSequence.Append(image.DOFade(0f, duration).SetEase(Ease.InQuad));
            flashSequence.OnComplete(() =>
            {
                image.gameObject.SetActive(false);
                onRevealed?.Invoke();
            });
        }

        //在白幕完全遮挡时交接页面，再以独立黑幕淡出。
        public void PlayWhiteInBlackOut(Image image, float fadeInDuration, float fadeOutDuration, System.Action switchScene)
        {
            resultTransitionSequence?.Kill();

            Color tempColor = Color.white;
            tempColor.a = 0f;
            image.color = tempColor;

            image.gameObject.SetActive(true);

            Sequence seq = PresentationSequence();
            resultTransitionSequence = seq;

            seq.Append(image.DOFade(1f, fadeInDuration).SetEase(Ease.OutQuad));

            seq.AppendCallback(() =>
            {
                switchScene();
                image.color = Color.black;
                image.transform.SetAsLastSibling();
            });

            seq.Append(image.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad))
               .OnComplete(() =>
               {
                   image.gameObject.SetActive(false);
               });
        }

        //界面关闭时解除视频回调并取消开场计时和白幕序列。
        private void OnDestroy()
        {
            if (videoPlayer != null)
            {
                videoPlayer.frameReady -= PlayIntroAudio;
                videoPlayer.errorReceived -= OnVideoError;
            }
            introTimer?.Kill();
            flashSequence?.Kill();
            resultTransitionSequence?.Kill();
            if (GakaMapData.activeAnimation == this)
            {
                GakaMapData.activeAnimation = null;
                UiMapData.isLocKBack = false;
            }
            //连续抽卡时旧实例也会销毁，只在返回仍然打开的招募页时恢复预览。
            var preview = GakaMapData.preview;
            if (GakaMapData.activeAnimation == null && preview != null && preview.isActiveAndEnabled && preview.isPaused)
                preview.Play();
        }

        //设置初始透明度，不启动补间。
        private void SetAlpha(Image img, float alpha)
        {
            if (img != null)
            {
                Color c = img.color;
                c.a = alpha;
                img.color = c;
            }
        }
    }
}

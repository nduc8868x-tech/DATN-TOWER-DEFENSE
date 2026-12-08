using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuEntrance : MonoBehaviour
{
    private const float LogoDropTime = .34f;
    private const float LogoImpactTime = .10f;
    private const float LogoFirstHopTime = .35f;
    private const float LogoSecondImpactTime = .07f;
    private const float LogoSecondHopTime = .21f;
    private const float LogoSettleTime = .12f;
    private const float LogoDuration = LogoDropTime + LogoImpactTime + LogoFirstHopTime
        + LogoSecondImpactTime + LogoSecondHopTime + LogoSettleTime;

    private const float ControlsSpeed = 2f;
    private const float BottomDelay = .15f;
    private const float IconStagger = .14f;
    private const float SlideTime = .85f;
    private const float FirstBounceTime = .32f;
    private const float SecondBounceTime = .19f;
    private const float IconDuration = SlideTime + FirstBounceTime + SecondBounceTime;
    private const float RegistrationDuration = 1.55f;
    private const float MaxFrameStep = 1f / 15f;

    [SerializeField] private RectTransform logo;
    [SerializeField] private RectTransform play;
    [SerializeField] private RectTransform[] topIcons;
    [SerializeField] private RectTransform[] bottomIcons;
    [SerializeField] private RectTransform registration;

    private IEnumerator Start()
    {
        Canvas.ForceUpdateCanvases();
        var canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        var title = new EntrancePose(logo);
        var playButton = new EntrancePose(play, canvas, -1);
        var top = CaptureIcons(topIcons, canvas, 1);
        var bottom = CaptureIcons(bottomIcons, canvas, -1);
        var registrationParent = (RectTransform)registration.parent;
        var registrationRest = registration.anchoredPosition;
        var reveal = CreateRegistrationReveal(registrationParent);
        var visibleRest = registration.anchoredPosition;
        var boardBottom = reveal.InverseTransformPoint(registration.TransformPoint(
            new Vector3(registration.rect.center.x, registration.rect.yMin)));
        float tuckedY = visibleRest.y + reveal.rect.yMax - boardBottom.y + 1f;

        float lastIconStart = Mathf.Max(
            Mathf.Max(0, top.Length - 1) * IconStagger,
            BottomDelay + Mathf.Max(0, bottom.Length - 1) * IconStagger);
        float controlsDuration = Mathf.Max(lastIconStart + IconDuration, IconDuration + RegistrationDuration);
        float duration = LogoDuration + controlsDuration / ControlsSpeed;

        float elapsed = 0f;
        while (true)
        {
            PlaceLogo(title, elapsed);
            float controlsTime = (elapsed - LogoDuration) * ControlsSpeed;
            PlaceIcons(top, controlsTime, 1);
            PlaceIcons(bottom, controlsTime - BottomDelay, -1);
            PlaceIcon(playButton, controlsTime, -1);
            float dropProgress = Mathf.Clamp01((controlsTime - IconDuration) / RegistrationDuration);
            float y = Mathf.SmoothStep(tuckedY, visibleRest.y, dropProgress);
            registration.anchoredPosition = new Vector2(visibleRest.x, y);

            if (elapsed >= duration)
            {
                registration.SetParent(registrationParent, true);
                registration.SetSiblingIndex(reveal.GetSiblingIndex());
                registration.anchoredPosition = registrationRest;
                Destroy(reveal.gameObject);
                yield break;
            }

            yield return null;
            // A single long startup frame should not skip the drop or the first impact.
            elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxFrameStep);
        }
    }

    private RectTransform CreateRegistrationReveal(RectTransform parent)
    {
        // Clip the sign and its ropes where they emerge from behind the Play button.
        float ropeExit = play.rect.yMin + play.rect.height * .14f;
        float top = parent.InverseTransformPoint(play.TransformPoint(
            new Vector3(play.rect.center.x, ropeExit))).y;
        var reveal = (RectTransform)new GameObject("Registration Reveal", typeof(RectTransform), typeof(RectMask2D)).transform;
        reveal.gameObject.layer = registration.gameObject.layer;
        reveal.SetParent(parent, false);
        reveal.SetSiblingIndex(registration.GetSiblingIndex());
        reveal.anchorMin = reveal.anchorMax = new Vector2(.5f, .5f);
        reveal.pivot = new Vector2(.5f, 1f);
        reveal.anchoredPosition = new Vector2(0, top - parent.rect.center.y);
        reveal.sizeDelta = new Vector2(parent.rect.width, top - parent.rect.yMin);
        registration.SetParent(reveal, true);
        return reveal;
    }

    private static void PlaceLogo(EntrancePose pose, float time)
    {
        float dropHeight = pose.Transform.rect.height * pose.Scale.y * .36f;
        float gravity = 2f * dropHeight / (LogoDropTime * LogoDropTime);
        float height = 0f;
        float scale = 1f;
        float deformation = 0f;

        if (time < LogoDropTime)
        {
            float progress = Mathf.Clamp01(time / LogoDropTime);
            height = dropHeight * (1f - progress * progress);
            scale = Mathf.SmoothStep(.42f, 1f, progress);
            deformation = .12f * Mathf.Sin(Mathf.PI * progress);
        }
        else
        {
            time -= LogoDropTime;
            if (time < LogoImpactTime)
                deformation = Squash(time, LogoImpactTime, .24f);
            else if ((time -= LogoImpactTime) < LogoFirstHopTime)
                height = Hop(time, LogoFirstHopTime, gravity, out deformation);
            else if ((time -= LogoFirstHopTime) < LogoSecondImpactTime)
                deformation = Squash(time, LogoSecondImpactTime, .12f);
            else if ((time -= LogoSecondImpactTime) < LogoSecondHopTime)
                height = Hop(time, LogoSecondHopTime, gravity, out deformation);
            else if ((time -= LogoSecondHopTime) < LogoSettleTime)
                deformation = Squash(time, LogoSettleTime, .06f);
        }

        float xScale = scale * (1f - deformation * .6f);
        float yScale = scale * (1f + deformation);
        // The logo sprite has transparent padding under the lettering.
        // Use the visible lower edge as the contact point during squash and stretch.
        float contactToPivot = -(pose.Transform.rect.yMin + pose.Transform.rect.height * .19f) * pose.Scale.y;
        pose.Transform.anchoredPosition = pose.Position + Vector2.up * (height + contactToPivot * (yScale - 1f));
        pose.Transform.localScale = new Vector3(pose.Scale.x * xScale, pose.Scale.y * yScale, pose.Scale.z);
    }

    private static float Squash(float time, float duration, float amount) =>
        -amount * Mathf.Sin(Mathf.PI * time / duration);

    private static float Hop(float time, float duration, float gravity, out float stretch)
    {
        stretch = .045f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * time / duration));
        return .5f * gravity * time * (duration - time);
    }

    private static EntrancePose[] CaptureIcons(RectTransform[] icons, RectTransform canvas, int side)
    {
        var poses = new EntrancePose[icons.Length];
        for (int i = 0; i < icons.Length; i++)
            poses[i] = new EntrancePose(icons[i], canvas, side);
        return poses;
    }

    private static void PlaceIcons(EntrancePose[] icons, float elapsed, int side)
    {
        for (int i = 0; i < icons.Length; i++)
            PlaceIcon(icons[i], elapsed - i * IconStagger, side);
    }

    private static void PlaceIcon(EntrancePose icon, float time, int side)
    {
        float height = icon.Transform.rect.height;
        float y = icon.Position.y;
        if (time < SlideTime)
        {
            float progress = Mathf.Clamp01(time / SlideTime);
            y = Mathf.Lerp(icon.OffscreenY, y, progress * progress);
        }
        else if (time < SlideTime + FirstBounceTime)
            y += side * height * .20f * BounceArc((time - SlideTime) / FirstBounceTime);
        else if (time < IconDuration)
            y += side * height * .06f * BounceArc((time - SlideTime - FirstBounceTime) / SecondBounceTime);

        float squash = Mathf.Clamp01(1f - Mathf.Abs(time - SlideTime) / .085f);
        icon.Transform.anchoredPosition = new Vector2(icon.Position.x, y);
        icon.Transform.localScale = new Vector3(
            icon.Scale.x * (1f + .05f * squash),
            icon.Scale.y * (1f - .10f * squash),
            icon.Scale.z);
    }

    private static float BounceArc(float progress) => 4f * progress * (1f - progress);

    private readonly struct EntrancePose
    {
        public readonly RectTransform Transform;
        public readonly Vector2 Position;
        public readonly Vector3 Scale;
        public readonly float OffscreenY;

        public EntrancePose(RectTransform transform, RectTransform canvas = null, int side = 0)
        {
            Transform = transform;
            Position = transform.anchoredPosition;
            Scale = transform.localScale;
            OffscreenY = Position.y;

            if (canvas == null)
                return;

            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas, transform);
            float distance = side > 0 ? canvas.rect.yMax - bounds.min.y + 4f : canvas.rect.yMin - bounds.max.y - 4f;
            OffscreenY += transform.parent.InverseTransformVector(canvas.TransformVector(Vector3.up * distance)).y;
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

public static class PageTool 
{
    private static float snapDuration = 0.3f;
    private static Ease snapEase = Ease.OutCubic;
    private static Tween snapTween;

    public static int JumpToPage(ScrollRect sv, int pageIndex)
    {
        int total = sv.content.childCount;
        if (total <= 1) return 0;

        int idx = Mathf.Clamp(pageIndex, 0, total - 1);
        if (snapTween != null) snapTween.Kill();
        sv.horizontalNormalizedPosition = (float)idx / (total - 1);
        return idx;
    }

    public static int OnClickNextPage(ScrollRect sv, int currentPageIndex)
    {
        if (sv.content.childCount <= 1 || currentPageIndex >= sv.content.childCount - 1)
            return currentPageIndex;
        return ScrollToPage(sv, currentPageIndex + 1);
    }

    public static int OnClickPrevPage(ScrollRect sv, int currentPageIndex)
    {
        if (sv.content.childCount <= 1 || currentPageIndex <= 0)
            return Mathf.Max(0, currentPageIndex);
        return ScrollToPage(sv, currentPageIndex - 1);
    }

    public static int ScrollToPage(ScrollRect sv, int targetPageIndex)
    {
        int total = sv.content.childCount;
        if (total <= 1) return 0;

        int idx = Mathf.Clamp(targetPageIndex, 0, total - 1);

        if (snapTween != null) snapTween.Kill();
        snapTween = DOTween.To(
            () => sv.horizontalNormalizedPosition,
            x => sv.horizontalNormalizedPosition = x,
            (float)idx / (total - 1),
            snapDuration
        ).SetEase(snapEase);

        return idx;
    }

    public static int SnapToNearestPage(ScrollRect sv, int currentPageIndex)
    {
        if (sv.content.childCount <= 1) return 0;

        int nearestPage = Mathf.RoundToInt(sv.horizontalNormalizedPosition * (sv.content.childCount - 1));

        float velocity = sv.velocity.x;
        if (Mathf.Abs(velocity) > 800f) nearestPage += velocity > 0 ? -1 : 1;

        return ScrollToPage(sv, Mathf.Clamp(nearestPage, 0, sv.content.childCount - 1));
    }
}

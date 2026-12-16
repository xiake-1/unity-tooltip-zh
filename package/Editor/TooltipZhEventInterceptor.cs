using System.Reflection;
using UnityEngine.UIElements;

namespace TooltipZh
{
    // 在事件被读取时翻译，不持有窗口，不改变 VisualElement 或复用事件的原文。
    internal static class TooltipZhEventInterceptor
    {
        internal static MethodInfo Getter() => typeof(TooltipEvent).GetProperty(nameof(TooltipEvent.tooltip))?.GetGetMethod();
    }
}

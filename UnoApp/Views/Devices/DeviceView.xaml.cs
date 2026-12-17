/* Copyright 2022 Christian Fortini

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/

using Microsoft.UI.Xaml.Input;

namespace UnoApp.Views.Devices;

/// <summary>
/// An empty page that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class DeviceView : ContentControl
{
    public DeviceView()
    {
        this.InitializeComponent();

        // Stop restoring the scroll position as soon as the user interacts with the page (see OnContentChanged)
        AddHandler(PointerWheelChangedEvent, new PointerEventHandler((s, e) => StopRestoringScrollPosition()), handledEventsToo: true);
        AddHandler(PointerPressedEvent, new PointerEventHandler((s, e) => StopRestoringScrollPosition()), handledEventsToo: true);
        AddHandler(KeyDownEvent, new KeyEventHandler((s, e) => StopRestoringScrollPosition()), handledEventsToo: true);
    }

    // When switching to another device, keep the page scrolled about the same distance down, as a best effort.
    // Each kind of device has its own page template, each with its own ScrollViewer (named DevicePageScrollViewer),
    // so switching to a device of another kind creates a new ScrollViewer scrolled to the top. The page can also
    // be shorter at first, e.g., until its link lists are built. So for a short time after the switch, we re-apply
    // the previous scroll offset every time the page is laid out, limited by the new page height.
    protected override void OnContentChanged(object oldContent, object newContent)
    {
        // Remember how far down the previous device page was scrolled, if there was one
        var previousScrollViewer = GetPageScrollViewer(findIfNeeded: false);
        if (previousScrollViewer != null)
        {
            scrollOffsetToRestore = previousScrollViewer.VerticalOffset;
            restoreScrollPositionUntil = DateTime.Now + RestoreScrollPositionDuration;
            isRestoringScrollPosition = true;

            // Hide the new page until it is scrolled to that position, so it doesn't visibly jump there
            hideUntil = DateTime.Now + MaxHideDuration;
            Opacity = 0;
            ShowAfterMaxHideDuration();
        }

        base.OnContentChanged(oldContent, newContent);

        // Find the ScrollViewer of the new page, and restore the scroll position if needed, as the page is laid out
        if (!isLayoutHandlerAttached)
        {
            isLayoutHandlerAttached = true;
            LayoutUpdated += OnLayoutUpdated;
        }
    }

    private void OnLayoutUpdated(object? sender, object e)
    {
        if (isRestoringScrollPosition && DateTime.Now > restoreScrollPositionUntil)
        {
            isRestoringScrollPosition = false;
        }

        var scrollViewer = GetPageScrollViewer(findIfNeeded: true);
        var isScrolledToPosition = false;
        if (scrollViewer != null && isRestoringScrollPosition)
        {
            var offset = Math.Min(scrollOffsetToRestore, scrollViewer.ScrollableHeight);
            if (Math.Abs(scrollViewer.VerticalOffset - offset) > 1)
            {
                // Takes effect on a next layout pass
                scrollViewer.ChangeView(null, offset, null, disableAnimation: true);
            }
            else
            {
                isScrolledToPosition = true;
            }
        }

        // Show the page once scrolled to position, or if it takes too long, or if not restoring anymore
        if (Opacity == 0 && (isScrolledToPosition || !isRestoringScrollPosition || DateTime.Now > hideUntil))
        {
            Opacity = 1;
        }

        // Done once we have the page ScrollViewer and we are not restoring its scroll position anymore
        if (scrollViewer != null && !isRestoringScrollPosition && Opacity != 0)
        {
            isLayoutHandlerAttached = false;
            LayoutUpdated -= OnLayoutUpdated;
        }
    }

    private void StopRestoringScrollPosition()
    {
        isRestoringScrollPosition = false;
        Opacity = 1;
    }

    // Safety net: make sure the page is shown even if no layout pass happens after hiding it
    private async void ShowAfterMaxHideDuration()
    {
        await Task.Delay(MaxHideDuration);
        if (DateTime.Now >= hideUntil)
        {
            Opacity = 1;
        }
    }

    // Return the ScrollViewer of the current device page, finding it if needed.
    // The cached one is dropped if it does not belong to this view anymore, e.g., after switching page template.
    private ScrollViewer? GetPageScrollViewer(bool findIfNeeded)
    {
        if (pageScrollViewer != null && !IsInThisView(pageScrollViewer))
        {
            pageScrollViewer = null;
        }

        if (pageScrollViewer == null && findIfNeeded)
        {
            pageScrollViewer = XAMLHelpers.FindElementByName(this, PageScrollViewerName) as ScrollViewer;
        }

        return pageScrollViewer;
    }

    private bool IsInThisView(DependencyObject element)
    {
        for (var e = VisualTreeHelper.GetParent(element); e != null; e = VisualTreeHelper.GetParent(e))
        {
            if (e == this)
                return true;
        }
        return false;
    }

    private const string PageScrollViewerName = "DevicePageScrollViewer";
    private static readonly TimeSpan RestoreScrollPositionDuration = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan MaxHideDuration = TimeSpan.FromMilliseconds(300);
    private DateTime hideUntil;
    private ScrollViewer? pageScrollViewer;
    private double scrollOffsetToRestore;
    private DateTime restoreScrollPositionUntil;
    private bool isRestoringScrollPosition;
    private bool isLayoutHandlerAttached;
}

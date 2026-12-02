using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WindowsX.Shell.Controls
{
    public class PanelSwitcher : Panel
    {
        public static readonly DependencyProperty SelectedIndexProperty =
            DependencyProperty.Register(nameof(SelectedIndex), typeof(int), typeof(PanelSwitcher),
                new PropertyMetadata(0, OnSelectedIndexChanged));

        public int SelectedIndex
        {
            get => (int)GetValue(SelectedIndexProperty);
            set => SetValue(SelectedIndexProperty, value);
        }

        public static readonly DependencyProperty TransitionDurationProperty =
            DependencyProperty.Register(nameof(TransitionDuration), typeof(double), typeof(PanelSwitcher),
                new PropertyMetadata(400.0));

        public double TransitionDuration
        {
            get => (double)GetValue(TransitionDurationProperty);
            set => SetValue(TransitionDurationProperty, value);
        }

        private bool isAnimating;
        private int currentIndex;

        public PanelSwitcher()
        {
            Loaded += (s, e) =>
            {
                currentIndex = SelectedIndex;
                LayoutAll(SelectedIndex);
            };

            SizeChanged += (s, e) =>
            {
                isAnimating = false;
                currentIndex = SelectedIndex;
                LayoutAll(SelectedIndex);
            };
        }

        private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var panelSwitcher = (PanelSwitcher)d;

            if (!panelSwitcher.IsLoaded)
            {
                return;
            }

            var newIndex = (int)e.NewValue;
            if (newIndex == panelSwitcher.currentIndex)
            {
                return;
            }

            panelSwitcher.SwitchTo(newIndex, newIndex > panelSwitcher.currentIndex);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var max = new Size();

            foreach (UIElement child in InternalChildren)
            {
                child.Measure(availableSize);

                max.Width = Math.Max(max.Width, child.DesiredSize.Width);
                max.Height = Math.Max(max.Height, child.DesiredSize.Height);
            }

            var availableWidth = double.IsInfinity(availableSize.Width) ? max.Width : availableSize.Width;
            var availableHeight = double.IsInfinity(availableSize.Height) ? max.Height : availableSize.Height;

            return new Size(availableWidth, availableHeight);
        }


        protected override Size ArrangeOverride(Size finalSize)
        {
            foreach (UIElement child in InternalChildren)
            {
                child.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
            }

            return finalSize;
        }

        public void Next()
        {
            if (isAnimating)
                return;

            if (InternalChildren.Count == 0)
                return;

            SwitchTo((SelectedIndex + 1) % InternalChildren.Count, true);
        }

        public void Prev()
        {
            if (isAnimating)
                return;

            if (InternalChildren.Count == 0)
                return;

            SwitchTo((SelectedIndex - 1 + InternalChildren.Count) % InternalChildren.Count, false);
        }

        public void GoTo(int index)
        {
            if (index < 0 || index >= InternalChildren.Count)
                return;

            SwitchTo(index, index > SelectedIndex);
        }

        private void SwitchTo(int newIndex, bool forward)
        {
            if (newIndex < 0 || newIndex >= InternalChildren.Count)
                return;

            if (newIndex == currentIndex)
                return;

            if (this.ActualWidth <= 0)
                return;

            int oldIndex = currentIndex;
            var oldTransform = GetTransform(InternalChildren[oldIndex]);
            var newTransform = GetTransform(InternalChildren[newIndex]);

            isAnimating = true;

            oldTransform.BeginAnimation(TranslateTransform.XProperty, null);
            oldTransform.X = 0;
            newTransform.BeginAnimation(TranslateTransform.XProperty, null);
            newTransform.X = forward ? this.ActualWidth : -this.ActualWidth;

            var duration = TimeSpan.FromMilliseconds(TransitionDuration);
            var ease = new CubicEase { EasingMode = EasingMode.EaseInOut };

            var oldAnim = new DoubleAnimation(forward ? -this.ActualWidth : this.ActualWidth, duration) { EasingFunction = ease };
            oldAnim.Completed += (s, e) =>
            {
                isAnimating = false;
                ResetOffscreen(newIndex, this.ActualWidth);
            };

            var newAnim = new DoubleAnimation(0, duration) { EasingFunction = ease };

            oldTransform.BeginAnimation(TranslateTransform.XProperty, oldAnim);
            newTransform.BeginAnimation(TranslateTransform.XProperty, newAnim);

            currentIndex = newIndex;
            SetValue(SelectedIndexProperty, newIndex);
        }

        private void LayoutAll(int visibleIndex)
        {
            if (this.ActualWidth <= 0)
                return;

            for (int i = 0; i < InternalChildren.Count; i++)
            {
                var translateTransform = GetTransform(InternalChildren[i]);
                translateTransform.BeginAnimation(TranslateTransform.XProperty, null);
                translateTransform.X = i == visibleIndex ? 0 : this.ActualWidth;
            }
        }

        private void ResetOffscreen(int visibleIndex, double width)
        {
            for (int i = 0; i < InternalChildren.Count; i++)
            {
                if (i == visibleIndex)
                    continue;

                var translateTransform = GetTransform(InternalChildren[i]);
                translateTransform.BeginAnimation(TranslateTransform.XProperty, null);
                translateTransform.X = width;
            }
        }

        private TranslateTransform GetTransform(UIElement uIElement)
        {
            if (uIElement.RenderTransform is TranslateTransform translateTransform)
                return translateTransform;
            translateTransform = new TranslateTransform();
            uIElement.RenderTransform = translateTransform;
            return translateTransform;
        }
    }
}

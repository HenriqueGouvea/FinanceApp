namespace FinanceApp.Controls;

/// <summary>
/// A finger pressing and holding, with a ring growing under it while it holds: shows the gesture instead of only naming
/// it. It plays a few times once it is on screen, then rests, so it neither distracts nor keeps the screen redrawing.
/// </summary>
public class HoldGestureAnimation : Grid
{
    private const string AnimationName = "HoldGesture";
    private const uint CycleLength = 2200;
    private const int Cycles = 6;
    private const double RestingRingScale = 0.4;

    private readonly Border _ring;
    private readonly Label _finger;
    private bool _hasPlayed;

    public HoldGestureAnimation()
    {
        WidthRequest = 44;
        HeightRequest = 44;
        InputTransparent = true;

        _ring = new Border
        {
            WidthRequest = 40,
            HeightRequest = 40,
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Scale = RestingRingScale,
            Opacity = 0.5
        };
        _ring.SetDynamicResource(BackgroundColorProperty, "BillAccent");
        _finger = new Label
        {
            Text = "👆",
            FontSize = 22,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            TranslationY = 8
        };
        Add(_ring);
        Add(_finger);

        // It is only given a size once it is shown.
        SizeChanged += (_, _) => Play();
        Unloaded += (_, _) => this.AbortAnimation(AnimationName);
    }

    private void Play()
    {
        if (_hasPlayed || Width <= 0)
            return;

        _hasPlayed = true;
        var cycle = 0;
        new Animation
        {
            // The finger goes down, holds while the ring grows, and lifts.
            { 0, 0.15, new Animation(v => _finger.Scale = v, 1, 0.82, Easing.CubicOut) },
            { 0.15, 0.7, new Animation(v => _ring.Scale = v, RestingRingScale, 1, Easing.CubicOut) },
            { 0.7, 0.85, new Animation(v => _finger.Scale = v, 0.82, 1, Easing.CubicIn) },
            { 0.7, 0.95, new Animation(v => _ring.Scale = v, 1, RestingRingScale, Easing.CubicIn) }
        }.Commit(this, AnimationName, length: CycleLength, repeat: () => ++cycle < Cycles);
    }
}

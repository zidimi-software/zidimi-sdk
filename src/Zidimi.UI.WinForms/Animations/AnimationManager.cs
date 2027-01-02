using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Zidimi.UI.WinForms.Compat;
using Zidimi.UI.WinForms.Enums;
using WinFormsTimer = System.Windows.Forms.Timer;

namespace Zidimi.UI.WinForms.Animations;

/// <summary>
/// Manages animations for UI controls. Supports both singular (single animation)
/// and multi-animation modes (e.g., ripple effects with multiple simultaneous animations).
/// </summary>
public sealed class AnimationManager : IDisposable
{
    private readonly WinFormsTimer _animationTimer;
    private readonly List<double> _progresses = [];
    private readonly List<Point> _sources = [];
    private readonly List<AnimationDirection> _directions = [];
    private readonly List<object?[]> _data = [];
    private readonly object _lock = new();

    private bool _singular = true;
    private bool _interruptAnimation = true;
    private double _increment = 0.03;
    private double _secondaryIncrement = 0.03;
    private AnimationType _animationType = AnimationType.EaseOut;

    private const double MinValue = 0.0;
    private const double MaxValue = 1.0;

    /// <summary>
    /// Occurs when an animation finishes (reaches 0 or 1).
    /// </summary>
    public event EventHandler? AnimationFinished;

    /// <summary>
    /// Occurs on each animation frame (progress update).
    /// </summary>
    public event EventHandler? AnimationProgress;

    /// <summary>
    /// Gets or sets whether only one animation is active at a time.
    /// When false, multiple animations can run simultaneously (e.g., ripple effects).
    /// </summary>
    public bool Singular
    {
        get => _singular;
        set
        {
            lock (_lock)
            {
                if (_singular == value) return;
                _singular = value;
                if (!_singular)
                {
                    _animationTimer.Enabled = false;
                    _progresses.Clear();
                    _sources.Clear();
                    _directions.Clear();
                    _data.Clear();
                }
                else if (_progresses.Count == 0)
                {
                    // Initialize singular mode with default values
                    _progresses.Add(MinValue);
                    _sources.Add(Point.Empty);
                    _directions.Add(AnimationDirection.In);
                    _data.Add(Array.Empty<object>());
                }
            }
        }
    }

    /// <summary>
    /// Gets or sets whether a new animation interrupts the current one.
    /// </summary>
    public bool InterruptAnimation
    {
        get => _interruptAnimation;
        set => _interruptAnimation = value;
    }

    /// <summary>
    /// Gets or sets the animation increment per frame (0.0 to 1.0).
    /// </summary>
    public double Increment
    {
        get => _increment;
        set => _increment = Net48Polyfills.Clamp(value, 0.001, 1.0);
    }

    /// <summary>
    /// Gets or sets the secondary increment (used for Out direction in some modes).
    /// </summary>
    public double SecondaryIncrement
    {
        get => _secondaryIncrement;
        set => _secondaryIncrement = Net48Polyfills.Clamp(value, 0.001, 1.0);
    }

    /// <summary>
    /// Gets or sets the easing type.
    /// </summary>
    public AnimationType AnimationType
    {
        get => _animationType;
        set => _animationType = value;
    }

    /// <summary>
    /// Gets whether any animation is currently running.
    /// </summary>
    public bool IsAnimating
    {
        get
        {
            lock (_lock)
            {
                return _animationTimer.Enabled && _progresses.Count > 0;
            }
        }
    }

    /// <summary>
    /// Gets the number of active animations.
    /// </summary>
    public int AnimationCount
    {
        get
        {
            lock (_lock)
            {
                return _progresses.Count;
            }
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnimationManager"/> class.
    /// </summary>
    /// <param name="singular">If true, only one animation is supported at a time.</param>
    public AnimationManager(bool singular = true)
    {
        _animationTimer = new WinFormsTimer { Interval = 16, Enabled = false }; // ~60 FPS
        _animationTimer.Tick += AnimationTimer_Tick;

        Singular = singular;
    }

    private void AnimationTimer_Tick(object? sender, EventArgs e)
    {
        List<int> completedIndices = [];

        lock (_lock)
        {
            for (int i = 0; i < _progresses.Count; i++)
            {
                UpdateProgress(i);

                if (!_singular)
                {
                    CheckMultiAnimationCompletion(i, completedIndices);
                }
                else
                {
                    CheckSingularAnimationCompletion(i, completedIndices);
                }
            }

            bool anyCompleted = completedIndices.Count > 0;

            // Remove completed animations (in reverse order to maintain indices)
            foreach (int index in completedIndices)
            {
                RemoveAnimationAt(index);
            }

            if (_progresses.Count == 0)
            {
                _animationTimer.Stop();
            }

            if (anyCompleted)
            {
                AnimationFinished?.Invoke(this, EventArgs.Empty);
            }
        }

        AnimationProgress?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateProgress(int index)
    {
        var direction = _directions[index];
        double increment = GetIncrementForDirection(direction);

        _progresses[index] += (direction == AnimationDirection.In ||
                               direction == AnimationDirection.InOutIn ||
                               direction == AnimationDirection.InOutRepeatingIn)
            ? increment
            : -increment;

        // Clamp and handle direction changes
        if (_progresses[index] >= MaxValue)
        {
            _progresses[index] = MaxValue;
            HandleMaxReached(index);
        }
        else if (_progresses[index] <= MinValue)
        {
            _progresses[index] = MinValue;
            HandleMinReached(index);
        }
    }

    private double GetIncrementForDirection(AnimationDirection direction)
    {
        return (direction == AnimationDirection.Out ||
                direction == AnimationDirection.InOutOut ||
                direction == AnimationDirection.InOutRepeatingOut)
            ? _secondaryIncrement
            : _increment;
    }

    private void HandleMaxReached(int index)
    {
        var direction = _directions[index];
        _directions[index] = direction switch
        {
            AnimationDirection.In => AnimationDirection.In,
            AnimationDirection.InOutIn => AnimationDirection.InOutOut,
            AnimationDirection.InOutRepeatingIn => AnimationDirection.InOutRepeatingOut,
            AnimationDirection.InOut => AnimationDirection.Out,
            _ => direction
        };
    }

    private void HandleMinReached(int index)
    {
        var direction = _directions[index];
        _directions[index] = direction switch
        {
            AnimationDirection.Out => AnimationDirection.Out,
            AnimationDirection.InOutOut => AnimationDirection.InOutIn,
            AnimationDirection.InOutRepeatingOut => AnimationDirection.InOutRepeatingIn,
            AnimationDirection.OutIn => AnimationDirection.In,
            _ => direction
        };
    }

    private void CheckSingularAnimationCompletion(int index, List<int> completedIndices)
    {
        var direction = _directions[index];
        var progress = _progresses[index];

        bool isComplete = (direction == AnimationDirection.In && progress >= MaxValue) ||
                          (direction == AnimationDirection.Out && progress <= MinValue) ||
                          (direction == AnimationDirection.InOutIn && progress <= MinValue) ||
                          (direction == AnimationDirection.InOutOut && progress >= MaxValue) ||
                          (direction == AnimationDirection.InOut && progress <= MinValue) ||
                          (direction == AnimationDirection.OutIn && progress >= MaxValue);

        if (isComplete)
        {
            completedIndices.Add(index);
        }
    }

    private void CheckMultiAnimationCompletion(int index, List<int> completedIndices)
    {
        var direction = _directions[index];
        var progress = _progresses[index];

        bool isComplete = (direction == AnimationDirection.In && progress >= MaxValue) ||
                          (direction == AnimationDirection.Out && progress <= MinValue) ||
                          (direction == AnimationDirection.InOutIn && progress <= MinValue) ||
                          (direction == AnimationDirection.InOutOut && progress <= MinValue) ||
                          (direction == AnimationDirection.InOutRepeatingIn && progress <= MinValue) ||
                          (direction == AnimationDirection.InOutRepeatingOut && progress >= MaxValue);

        if (isComplete)
        {
            completedIndices.Add(index);
        }
    }

    private void RemoveAnimationAt(int index)
    {
        _progresses.RemoveAt(index);
        _sources.RemoveAt(index);
        _directions.RemoveAt(index);
        _data.RemoveAt(index);
    }

    /// <summary>
    /// Starts a new animation with the specified direction.
    /// </summary>
    /// <param name="direction">Animation direction.</param>
    /// <param name="source">Source point for animations like ripple (optional).</param>
    /// <param name="data">Custom data for the animation (optional).</param>
    public void StartAnimation(AnimationDirection direction, Point? source = null, object?[]? data = null)
    {
        lock (_lock)
        {
            if (!_animationTimer.Enabled || _interruptAnimation)
            {
                if (_singular && _directions.Count > 0)
                {
                    _directions[0] = direction;
                }
                else
                {
                    _directions.Add(direction);
                }

                if (_singular && _sources.Count > 0)
                {
                    _sources[0] = source ?? Point.Empty;
                }
                else
                {
                    _sources.Add(source ?? Point.Empty);
                }

                if (!(_singular && _progresses.Count > 0))
                {
                    _progresses.Add(direction == AnimationDirection.Out ||
                                    direction == AnimationDirection.InOutOut ||
                                    direction == AnimationDirection.InOutRepeatingOut
                        ? MaxValue
                        : MinValue);
                }

                if (_singular && _data.Count > 0)
                {
                    _data[0] = data ?? Array.Empty<object>();
                }
                else
                {
                    _data.Add(data ?? Array.Empty<object>());
                }
            }

            _animationTimer.Start();
        }
    }

    /// <summary>
    /// Gets the current progress (0.0 to 1.0) of the animation at the specified index.
    /// </summary>
    public double GetProgress(int index = 0)
    {
        lock (_lock)
        {
            if (index >= _progresses.Count) throw new ArgumentOutOfRangeException(nameof(index));
            return ApplyEasing(_progresses[index]);
        }
    }

    /// <summary>
    /// Gets the source point of the animation at the specified index.
    /// </summary>
    public Point GetSource(int index = 0)
    {
        lock (_lock)
        {
            if (index >= _sources.Count) throw new ArgumentOutOfRangeException(nameof(index));
            return _sources[index];
        }
    }

    /// <summary>
    /// Gets the direction of the animation at the specified index.
    /// </summary>
    public AnimationDirection GetDirection(int index = 0)
    {
        lock (_lock)
        {
            if (index >= _directions.Count) throw new ArgumentOutOfRangeException(nameof(index));
            return _directions[index];
        }
    }

    /// <summary>
    /// Gets the custom data of the animation at the specified index.
    /// </summary>
    public object?[] GetData(int index = 0)
    {
        lock (_lock)
        {
            if (index >= _data.Count) throw new ArgumentOutOfRangeException(nameof(index));
            return _data[index];
        }
    }

    /// <summary>
    /// Resets all animations.
    /// </summary>
    public void Reset()
    {
        lock (_lock)
        {
            _animationTimer.Stop();
            _progresses.Clear();
            _sources.Clear();
            _directions.Clear();
            _data.Clear();

            if (_singular)
            {
                _progresses.Add(MinValue);
                _sources.Add(Point.Empty);
                _directions.Add(AnimationDirection.In);
                _data.Add(Array.Empty<object>());
            }
        }
    }

    /// <summary>
    /// Stops all animations immediately.
    /// </summary>
    public void Stop()
    {
        lock (_lock)
        {
            _animationTimer.Stop();
        }
    }

    /// <summary>
    /// Sets the progress directly (singular mode only).
    /// </summary>
    public void SetProgress(double progress)
    {
        lock (_lock)
        {
            if (!_singular) throw new InvalidOperationException("Cannot set progress directly in multi-animation mode.");
            if (_progresses.Count == 0) throw new InvalidOperationException("No animation initialized.");
            _progresses[0] = Net48Polyfills.Clamp(progress, MinValue, MaxValue);
        }
    }

    /// <summary>
    /// Applies the configured easing function to a linear progress value.
    /// </summary>
    private double ApplyEasing(double linearProgress)
    {
        return _animationType switch
        {
            AnimationType.Linear => Easing.Linear(linearProgress),
            AnimationType.EaseIn => Easing.EaseIn(linearProgress),
            AnimationType.EaseOut => Easing.EaseOut(linearProgress),
            AnimationType.EaseInOut => Easing.EaseInOut(linearProgress),
            AnimationType.CustomQuadratic => Easing.CustomQuadratic(linearProgress),
            AnimationType.Cubic => Easing.Cubic(linearProgress),
            AnimationType.Quartic => Easing.Quartic(linearProgress),
            AnimationType.Quintic => Easing.Quintic(linearProgress),
            AnimationType.Sine => Easing.Sine(linearProgress),
            AnimationType.Exponential => Easing.Exponential(linearProgress),
            AnimationType.Circular => Easing.Circular(linearProgress),
            AnimationType.Back => Easing.Back(linearProgress),
            AnimationType.Elastic => Easing.Elastic(linearProgress),
            AnimationType.Bounce => Easing.Bounce(linearProgress),
            _ => linearProgress
        };
    }

    public void Dispose()
    {
        _animationTimer.Stop();
        _animationTimer.Dispose();
        AnimationFinished = null;
        AnimationProgress = null;
    }

    /// <summary>
    /// Static easing functions.
    /// </summary>
    private static class Easing
    {
        public static double Linear(double t) => t;

        public static double EaseIn(double t) => t * t;

        public static double EaseOut(double t) => 1 - (1 - t) * (1 - t);

        public static double EaseInOut(double t) =>
            t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;

        public static double CustomQuadratic(double t) => t * t * (3 - 2 * t); // Smoothstep

        public static double Cubic(double t) => t * t * t;

        public static double Quartic(double t) => t * t * t * t;

        public static double Quintic(double t) => t * t * t * t * t;

        public static double Sine(double t) => 1 - Math.Cos(t * Math.PI / 2);

        public static double Exponential(double t) => t == 0 ? 0 : Math.Pow(2, 10 * (t - 1));

        public static double Circular(double t) => 1 - Math.Sqrt(1 - t * t);

        public static double Back(double t)
        {
            const double c1 = 1.70158;
            const double c3 = c1 + 1;
            return c3 * t * t * t - c1 * t * t;
        }

        public static double Elastic(double t)
        {
            if (t == 0) return 0;
            if (t == 1) return 1;
            const double c4 = 2 * Math.PI / 3;
            return -Math.Pow(2, 10 * t - 10) * Math.Sin((t * 10 - 10.75) * c4);
        }

        public static double Bounce(double t)
        {
            const double n1 = 7.5625;
            const double d1 = 2.75;

            if (t < 1 / d1)
            {
                return n1 * t * t;
            }
            else if (t < 2 / d1)
            {
                return n1 * (t -= 1.5 / d1) * t + 0.75;
            }
            else if (t < 2.5 / d1)
            {
                return n1 * (t -= 2.25 / d1) * t + 0.9375;
            }
            else
            {
                return n1 * (t -= 2.625 / d1) * t + 0.984375;
            }
        }
    }
}
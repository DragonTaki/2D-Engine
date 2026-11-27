/* ----- ----- ----- ----- */
// UIScrollContainerHandler.cs
// Do not distribute or modify
// Author: DragonTaki (https://github.com/DragonTaki)
// Create Date: 2025/10/27
// Update Date: 2026/10/14
// Version: v1.5
/* ----- ----- ----- ----- */

using System;

using Engine.Mathematics;
using Engine.Platform;
using Engine.Timing;
using Engine.UI.Core.Elements;
using Engine.UI.Core.Renderers;
using Engine.UI.Utils;

namespace Engine.UI.Core.Handlers
{
    public class UIScrollContainerHandler : UIContainerHandler<UIScrollContainer, UIScrollContainerHandler, UIScrollContainerRenderer>
    {
        private UIScrollContainer ScrollContainer => Element as UIScrollContainer;

        public UIScrollContainerHandler() { }

        #region Inertia

        // A short post-release glide, not a long fling: velocity decays exponentially with
        // this time constant (~95% gone after 3x it), capped at MaxInertiaSpeed.
        private const float InertiaTimeConstant = 0.08f;
        private const float MaxInertiaSpeed = 2000f;      // units/second
        private const float InertiaStopSpeed = 20f;       // units/second
        // Past the normal range the glide dies this much faster, then the edge spring rebounds.
        private const float OverscrollInertiaDecayFactor = 4f;

        private float _inertiaVelocityY;

        /// <summary>Starts the post-release glide with the drag's release velocity.</summary>
        public void StartInertia(float velocityY) =>
            _inertiaVelocityY = Math.Clamp(velocityY, -MaxInertiaSpeed, MaxInertiaSpeed);

        /// <summary>Stops any glide in progress (e.g. on a new press or wheel scroll).</summary>
        public void StopInertia() => _inertiaVelocityY = 0f;

        /// <returns>True while the glide is still moving the content.</returns>
        private bool StepInertia()
        {
            if (_inertiaVelocityY == 0f)
                return false;

            float dt = GlobalTime.Timer.DeltaTimeInSeconds;
            float next = ScrollContainer.ScrollY + _inertiaVelocityY * dt;
            ScrollContainer.ScrollY = next;
            if (!ScrollContainer.AllowOverscroll && ScrollContainer.ScrollY != next)
                _inertiaVelocityY = 0f;

            bool overscrolled = ScrollContainer.ScrollY > 0f || ScrollContainer.ScrollY < ScrollContainer.MinNormalScrollY;
            float tau = overscrolled ? InertiaTimeConstant / OverscrollInertiaDecayFactor : InertiaTimeConstant;
            _inertiaVelocityY *= MathF.Exp(-dt / tau);

            if (Math.Abs(_inertiaVelocityY) < InertiaStopSpeed)
                _inertiaVelocityY = 0f;

            return _inertiaVelocityY != 0f;
        }

        #endregion

        /// <summary>
        /// Applies a physics target offset based on current scrolling velocity for rebound/inertia.
        /// </summary>
        /// <param name="velocity">Current vertical scrolling velocity.</param>
        private void ApplyVelocityBasedTarget(float velocity)
        {
            // For fast scroll, set the target position farther (e.g., 60px based on velocity)
            float targetOffset = Math.Sign(velocity) * Math.Min(Math.Abs(velocity), 60); // You can adjust this multiplier (e.g., 60) for higher velocities.

            // Apply target offset depending on scroll direction
            // Vertical only: adding the bare float went through the implicit
            // float -> Vector2F(f, f) conversion and shifted X by the same amount.
            Element.Physics.Position.Target = Element.Physics.Position.Current + new Vector2F(0, targetOffset);
            Element.Physics.Position.HasTarget = true;
        }

        /// <summary>
        /// Applies current alignment mode (Top or Bottom) when content size changes.
        /// </summary>
        public void ApplyAlignment()
        {
            if (!ScrollContainer.OverContent)
            {
                // Content smaller than viewport: Reset to top
                ScrollContainer.ScrollY = 0;
                return;
            }

            switch (ScrollContainer.VerticalAlignment)
            {
                case ScrollAlignment.Top:
                    ScrollContainer.ScrollY = 0;

                    Element.Physics.Position.Target = new Vector2F(Element.Physics.Position.Base.X, Element.GetCurrentAbsolutePosition().Y);
                    break;

                case ScrollAlignment.Bottom:
                    float absTopY = Element.GetCurrentAbsolutePosition().Y;
                    float gapY = -(ScrollContainer.ContentHeight - Element.Size.Y);
                    float absGapY = absTopY + gapY;
                    ScrollContainer.ScrollY = gapY;

                    Element.Physics.Position.Target = new Vector2F(Element.Physics.Position.Base.X, absGapY);
                    break;
            }
            Element.Physics.Position.HasTarget = false;
        }

        /// <summary>
        /// Handles mouse down events.
        /// </summary>
        /// <param name="e">Mouse event arguments.</param>
        /// <returns>True if event was handled, otherwise false.</returns>
        protected internal override bool HandleMouseDown(IMouseEvent e)
        {
            return ScrollContainer.InputHandler.OnMouseDown(e);
        }

        /// <summary>
        /// Handles mouse move events.
        /// </summary>
        /// <param name="e">Mouse event arguments.</param>
        /// <returns>True if event was handled, otherwise false.</returns>
        protected internal override bool HandleMouseMove(IMouseEvent e)
        {
            return ScrollContainer.InputHandler.OnMouseMove(e);
        }

        /// <summary>
        /// Handles mouse up events.
        /// </summary>
        /// <param name="e">Mouse event arguments.</param>
        /// <returns>True if event was handled, otherwise false.</returns>
        protected internal override bool HandleMouseUp(IMouseEvent e)
        {
            return ScrollContainer.InputHandler.OnMouseUp(e);
        }

        /// <summary>
        /// Handles mouse wheel events.
        /// </summary>
        /// <param name="e">Mouse event arguments.</param>
        /// <returns>True if event was handled, otherwise false.</returns>
        protected internal override bool HandleMouseWheel(IMouseEvent e)
        {
            return ScrollContainer.InputHandler.OnMouseWheel(e);
        }

        /// <summary>
        /// Updates scroll container every frame. Handles overscroll, inertia, and rebound behavior.
        /// </summary>
        protected internal override void OnUpdate()
        {
            bool gliding = StepInertia();
            ScrollContainer.ClampToOverscrollRange();

            // Only in-range wheel easing bypasses physics. Overscroll uses the drag spring.
            // A press (drag) takes the position back from the wheel.
            if (ScrollContainer.InputHandler.IsDragging)
                ScrollContainer.Wheel.Release();
            float offset = ScrollContainer.ScrollY;
            if (ScrollContainer.Wheel.Step(GlobalTime.Timer.DeltaTimeInSeconds, ref offset, ScrollContainer.MinNormalScrollY))
            {
                if (offset != ScrollContainer.ScrollY)
                    ScrollContainer.ScrollY = offset;
                Element.Physics.Position.HasTarget = false;
                Element.Physics.Velocity.Current = Vector2F.Zero;
                Element.Physics.Acceleration.Current = Vector2F.Zero;
                Element.Physics.Acceleration.Target = Vector2F.Zero;
                return;
            }

            if (!ScrollContainer.AllowOverscroll)
            {
                Element.Physics.Position.HasTarget = false;
                Element.Physics.Velocity.Current = Vector2F.Zero;
                Element.Physics.Acceleration.Current = Vector2F.Zero;
                Element.Physics.Acceleration.Target = Vector2F.Zero;
                return;
            }

            // Let the glide finish before the edge spring (below) pulls the content back.
            if (gliding)
            {
                Element.Physics.Position.HasTarget = false;
                return;
            }

            // Released outside the normal range: exponential rebound (smooth, no
            // overshoot), instead of the physics spring, which is slow after a drag (the input handler
            // zeroes its velocity every frame) and ends in a hard snap otherwise. While the pointer is
            // still down, the spring below keeps pulling against the drag as before.
            if (!ScrollContainer.InputHandler.IsDragging && !ScrollContainer.Wheel.IsOwner)
            {
                float current = ScrollContainer.ScrollY;
                float next = ScrollMath.ReboundStep(current, ScrollContainer.MinNormalScrollY, GlobalTime.Timer.DeltaTimeInSeconds);
                if (next != current)
                {
                    ScrollContainer.ScrollY = next;
                    Element.Physics.Position.HasTarget = false;
                    Element.Physics.Velocity.Current = Vector2F.Zero;
                    Element.Physics.Acceleration.Current = Vector2F.Zero;
                    Element.Physics.Acceleration.Target = Vector2F.Zero;
                    return;
                }
            }

            //Console.WriteLine($"ScrollY: {ScrollY}, gap: {-(ContentHeight - Size.Y)}, Physics.Position.Base: {Physics.Position.Base}, Physics.Position.Current: {Physics.Position.Current}, Physics.Position.Target: {Physics.Position.Target}");
            // If content fits within viewport, return to base position
            if (!ScrollContainer.OverContent)
            {
                // Moved
                if (ScrollContainer.ScrollY != 0)
                {
                    Element.Physics.Position.Target = Element.Physics.Position.Base;
                    Element.Physics.Position.HasTarget = true;
                }
                // Already back to base position
                else
                {
                    Element.Physics.Position.HasTarget = false;
                }
            }
            // Content is bigger than the viewport
            else
            {
                //Console.WriteLine($"ScrollY: {ScrollY}, gap: {-(ContentHeight - Size.Y)}");
                // Moved
                if (ScrollContainer.ScrollY != 0)
                {
                    if (ScrollContainer.ScrollY > 0)
                    {
                        Element.Physics.Position.Target = Element.Physics.Position.Base;
                        Element.Physics.Position.HasTarget = true;
                    }
                    else if (ScrollContainer.ScrollY < -(ScrollContainer.ContentHeight - Element.Size.Y))
                    {
                        Element.Physics.Position.Target = Element.Physics.Position.Base - new Vector2F(0, ScrollContainer.ContentHeight - Element.Size.Y);
                        Element.Physics.Position.HasTarget = true;
                    }
                    else
                    {
                        Element.Physics.Position.HasTarget = false;
                    }
                }
                // Already back to base position
                else
                {
                    Element.Physics.Position.HasTarget = false;
                }
            }
        }

        /// <summary>
        /// Resets input delta after processing input each frame.
        /// </summary>
        protected internal override void OnEndFrame()
        {
            ScrollContainer.InputHandler.EndFrame();
        }
    }
}

using Godot;
using Kubeo.Scripts.Client.Managers;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Server;
using System;

namespace Kubeo
{
    public partial class PlayerController : CharacterBody3D
    {
        [Export]
        public required AudioStreamPlayer3D jumpPlayer, footstepPlayer;

        private Player Player = null!;

        public enum CurrentAnimation
        {
            Idle,
            Walk,
            Jump,
        }

        float RunVal = 0, JumpVal = 0;

        public Vector3 Direction;

        [Export]
        public required AnimationTree animationTree;

        [Export]
        public required Node3D Armature;

        [Export]
        public SpringArm3D? springArm3D;

        [Export]
        public CurrentAnimation CurrentAnim;

        [Export]
        public Marker3D? marker3D;

        public long ServerUniqueId;

        public float Sensitivity = 0.5f;
        public Vector2 minMaxPitch = new(-60f, 60f);
        public float Step = 0.5f;
        public Vector3 Distance = new(15f, 0f, 15f);

        public bool inShiftLock = false;

        public float gravity = 40f;

        float coyoteTimer = 0f;
        const float COYOTE_TIME = 0.15f;
        bool jumpBuffered = false;
        float jumpBufferTimer = 0f;
        const float JUMP_BUFFER_TIME = 0.1f;

        // Jump state tracking
        bool isJumping = false;
        bool wasPreviouslyOnFloor = true;
        float jumpAnimationTimer = 0f;
        const float MIN_JUMP_ANIMATION_TIME = 0.3f; // Minimum time to show jump animation

        [Export] public float BodyTurnSpeed = 10f;

        // Touch screen camera support
        [Export] public float TouchSensitivity = 0.5f;
        [Export] public bool EnableTouchCamera = true;
        [Export] public float TouchDeadZone = 50f;



        private bool isTouchDragging = false;
        private Vector2 lastTouchPosition = Vector2.Zero;
        private int activeTouchIndex = -1;
        private Vector2 touchStartPosition = Vector2.Zero;

        private Vector3 lastSyncedPosition;

        public void SyncDelta()
        {
            if (IsMultiplayerAuthority())
                return;

            Vector3 newPos = Position;

            if (newPos == lastSyncedPosition) return;

            Position = lastSyncedPosition;

            var tween = GetTree().CreateTween();
            tween.TweenProperty(this, "position", newPos, .1f);

            // Store for next update
            lastSyncedPosition = newPos;
        }

        public override void _Ready()
        {
            Player = GetParent().GetParent<Player>();
            SetMultiplayerAuthority((int)ServerUniqueId);

            if (!IsMultiplayerAuthority())
            {
                springArm3D?.GetParent().QueueFree();
                springArm3D = null;
            }

            if (GameServer.Singleton != null)
            {
                Armature.GetNodeOrNull("Armature")?.QueueFree();
                animationTree.QueueFree();

                Armature = null!;
                animationTree = null!;
            }
        }

        void UpdateJumpTimers(double delta)
        {
            bool onFloor = IsOnFloor();

            if (onFloor)
                coyoteTimer = COYOTE_TIME;
            else
                coyoteTimer = Math.Max(coyoteTimer - (float)delta, 0f);

            if (Input.IsActionPressed("KCJump"))
            {
                jumpBuffered = true;
                jumpBufferTimer = JUMP_BUFFER_TIME;
            }
            if (jumpBuffered)
            {
                jumpBufferTimer -= (float)delta;
                if (jumpBufferTimer <= 0f)
                    jumpBuffered = false;
            }

            if (onFloor && !wasPreviouslyOnFloor)
            {
                isJumping = false;
                jumpAnimationTimer = 0f;
            }

            if (isJumping)
            {
                jumpAnimationTimer += (float)delta;
            }

            wasPreviouslyOnFloor = onFloor;
        }

        void ApplyGravity(double delta, ref Vector3 velocity)
        {
            if (!IsOnFloor())
            {
                if (velocity.Y > 0)
                    velocity.Y -= gravity * (float)delta;
                else
                    velocity.Y -= gravity * 1.6f * (float)delta;
            }
        }

        void TryDoJump(ref Vector3 velocity)
        {
            if (jumpBuffered && coyoteTimer > 0f)
            {
                //jumpPlayer.Play();
                velocity.Y = Players.Singleton.JumpPower;
                isJumping = true;
                jumpAnimationTimer = 0f;
                jumpBuffered = false;
                coyoteTimer = 0f;

                
            }
        }

        void UpdateAnimationState()
        {
            if (isJumping && (jumpAnimationTimer < MIN_JUMP_ANIMATION_TIME || Velocity.Y > 0))
            {
                CurrentAnim = CurrentAnimation.Jump;
            }
            else if (IsOnFloor())
            {
                if (Direction != Vector3.Zero && !ChatManager.Singleton.IsChatting)
                    CurrentAnim = CurrentAnimation.Walk;
                else
                    CurrentAnim = CurrentAnimation.Idle;
            }
        }

        void UpdateMovement(double delta)
        {
            UpdateJumpTimers(delta);
            Vector3 velocity = Velocity;
            ApplyGravity(delta, ref velocity);
            UpdateAnimationState();

            Vector2 inputDir = Input.GetVector("WCameraLeft", "WCameraRight", "WCameraForward", "WCameraBackward");


            TryDoJump(ref velocity);

            Direction = new Vector3(inputDir.X, 0, inputDir.Y)
                .Rotated(Vector3.Up, marker3D!.Rotation.Y)
                .Normalized();

            if (Direction != Vector3.Zero && !ChatManager.Singleton.IsChatting)
            {
                velocity.X = -Direction.X * Players.Singleton.Walkspeed;
                velocity.Z = -Direction.Z * Players.Singleton.Walkspeed;
            }
            else
            {
                velocity.X = Mathf.MoveToward(Velocity.X, 0, Players.Singleton.Walkspeed);
                velocity.Z = Mathf.MoveToward(Velocity.Z, 0, Players.Singleton.Walkspeed);
            }

            if (!ChatManager.Singleton.IsChatting)
                Velocity = velocity;
        }

        private float footstepTimer = 0f;
        private const float FOOTSTEP_INTERVAL = 0.4f;


        public void HandleAnimations(double delta)
        {
            float blendSpeed = 15f;

            switch (CurrentAnim)
            {
                case CurrentAnimation.Idle:
                    RunVal = Mathf.Lerp(RunVal, 0, blendSpeed * (float)delta);
                    JumpVal = Mathf.Lerp(JumpVal, 0, blendSpeed * (float)delta);
                    break;
                case CurrentAnimation.Walk:
                    RunVal = Mathf.Lerp(RunVal, 1, blendSpeed * (float)delta);
                    JumpVal = Mathf.Lerp(JumpVal, 0, blendSpeed * (float)delta);

                    //footstepTimer += (float)delta;
                    //if (footstepTimer >= FOOTSTEP_INTERVAL)
                    //{
                    //    footstepPlayer.Play();
                    //    footstepTimer = 0f;
                    //}
                    break;
                case CurrentAnimation.Jump:
                    RunVal = Mathf.Lerp(RunVal, 0, blendSpeed * (float)delta);
                    JumpVal = Mathf.Lerp(JumpVal, 1, blendSpeed * (float)delta);
                    break;
            }
        }

        void UpdateAnimTree()
        {
            animationTree?.Set("parameters/Run/blend_amount", RunVal);
            animationTree?.Set("parameters/Jump/blend_amount", JumpVal);
        }

        void HandleTouchCameraInput(InputEvent @event)
        {
            if (!EnableTouchCamera || !IsMultiplayerAuthority()) return;

            if (@event is InputEventScreenTouch touch)
            {
                if (touch.Pressed)
                {
                    if (activeTouchIndex == -1)
                    {
                        activeTouchIndex = touch.Index;
                        touchStartPosition = touch.Position;
                        lastTouchPosition = touch.Position;
                        isTouchDragging = false;
                    }
                }
                else
                {
                    if (touch.Index == activeTouchIndex)
                    {
                        activeTouchIndex = -1;
                        isTouchDragging = false;
                    }
                }
            }
            else if (@event is InputEventScreenDrag drag)
            {
                if (drag.Index == activeTouchIndex)
                {
                    Vector2 currentPos = drag.Position;

                    if (!isTouchDragging)
                    {
                        float distanceFromStart = touchStartPosition.DistanceTo(currentPos);
                        if (distanceFromStart > TouchDeadZone)
                        {
                            isTouchDragging = true;
                            lastTouchPosition = currentPos;
                        }
                        return;
                    }

                    Vector2 touchDelta = currentPos - lastTouchPosition;
                    lastTouchPosition = currentPos;

                    var camRot = marker3D!.RotationDegrees;
                    camRot -= new Vector3(touchDelta.Y, touchDelta.X, 0) * TouchSensitivity;
                    camRot.X = Mathf.Clamp(camRot.X, minMaxPitch.X, minMaxPitch.Y);
                    marker3D!.RotationDegrees = camRot;
                }
            }
        }

        void UpdateCameraAndRotation(double delta)
        {
            if (!IsMultiplayerAuthority())
                return;

            if (Input.IsMouseButtonPressed(MouseButton.Right))
                Input.MouseMode = Input.MouseModeEnum.Captured;
            else if (!isTouchDragging) // Don't change mouse mode during touch dragging
                Input.MouseMode = Input.MouseModeEnum.Visible;

            Distance.X = Math.Clamp(Distance.X, Distance.Y, Distance.Z);
            springArm3D!.SpringLength = Distance.X;

            if (Direction != Vector3.Zero && springArm3D.SpringLength > 0)
            {
                float targetYaw = Mathf.Atan2(-Direction.X, -Direction.Z);
                Vector3 rot = Armature.Rotation;
                rot.Y = Mathf.LerpAngle(rot.Y, targetYaw, BodyTurnSpeed * (float)delta);
                Armature.Rotation = rot;
            }

            Armature.GetNode<Node3D>("Armature/Skeleton3D/Head2").Visible = !false;

            if (springArm3D.SpringLength == 0 || inShiftLock)
            {
                var rot = marker3D!.Rotation;
                rot.Z = Rotation.Z;
                rot.X = Rotation.X;
                Armature.Rotation = rot;

                if (!inShiftLock)
                    Armature.GetNode<Node3D>("Armature/Skeleton3D/Head2").Visible = false;

                if (!isTouchDragging)
                    Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            UpdateAnimTree();
            HandleAnimations(delta);

            if (!IsMultiplayerAuthority())
                return;

            if (Position.Y < -2000)
            {
                Player.Health = 0;
            }

            UpdateCameraAndRotation(delta);
            Vector3 velocity = Velocity;

            // Always apply gravity
            ApplyGravity(delta, ref velocity);

            if (ChatManager.Singleton.IsChatting)
            {
                velocity.X = 0;
                velocity.Z = 0;

                jumpBuffered = false;
                UpdateAnimationState();
            }
            else
            {
                UpdateJumpTimers(delta);
                TryDoJump(ref velocity);
                UpdateAnimationState();

                Vector2 inputDir = Input.GetVector("WCameraLeft", "WCameraRight", "WCameraForward", "WCameraBackward");

                Direction = new Vector3(inputDir.X, 0, inputDir.Y)
                    .Rotated(Vector3.Up, marker3D!.Rotation.Y)
                    .Normalized();

                if (Direction != Vector3.Zero)
                {
                    velocity.X = -Direction.X * Players.Singleton.Walkspeed;
                    velocity.Z = -Direction.Z * Players.Singleton.Walkspeed;
                }
                else
                {
                    velocity.X = Mathf.MoveToward(Velocity.X, 0, Players.Singleton.Walkspeed);
                    velocity.Z = Mathf.MoveToward(Velocity.Z, 0, Players.Singleton.Walkspeed);
                }
            }

            Velocity = velocity;
            MoveAndSlide();
        }


        public override void _UnhandledInput(InputEvent @event)
        {
            if (!IsMultiplayerAuthority())
                return;

            if (OS.GetName() == "iOS" || OS.GetName() == "Android")
                HandleTouchCameraInput(@event);

            if (Input.IsActionJustPressed("l-ctrl") && !ChatManager.Singleton.IsChatting)
                inShiftLock = !inShiftLock;

            var camRot = marker3D!.RotationDegrees;
            if (@event is InputEventMouseMotion mm && Input.MouseMode == Input.MouseModeEnum.Captured)
                camRot -= new Vector3(mm.Relative.Y, mm.Relative.X, 0) * Sensitivity;
            camRot.X = Mathf.Clamp(camRot.X, minMaxPitch.X, minMaxPitch.Y);
            marker3D!.RotationDegrees = camRot;

            if (@event is InputEventMouseButton me && me.Pressed)
            {
                switch (me.ButtonIndex)
                {
                    case MouseButton.WheelUp:
                        Distance.X -= Step;
                        break;
                    case MouseButton.WheelDown:
                        Distance.X += Step;
                        break;
                }
            }
        }
    }
}
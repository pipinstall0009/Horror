namespace Horror.Logic.Player;

using Chickensoft.LogicBlocks;

public partial class PlayerLogic
{
  public partial record State
  {
    /// <summary>Player is alive and receiving input.</summary>
    public partial record Enabled : State,
      IGet<Input.Move>,
      IGet<Input.Sprint>,
      IGet<Input.Crouch>,
      IGet<Input.OnGrounded>,
      IGet<Input.ToggleFlashlight>,
      IGet<Input.PhysicsTick>,
      IGet<Input.Disable>
    {
      private float _stepTimer;

      public Enabled()
      {
        this.OnEnter(() => Output(new Output.SetEnabled(true)));
      }

      public Transition On(in Input.Move input)
      {
        var data = Get<Data>();
        data.MoveDirectionX = input.X;
        data.MoveDirectionZ = input.Z;

        if (!data.IsGrounded)
        {
          return ToSelf();
        }

        var moving = input.X != 0f || input.Z != 0f;
        if (moving)
        {
          return this is Walking ? ToSelf() : To<Walking>();
        }

        return this is Idle ? ToSelf() : To<Idle>();
      }

      public Transition On(in Input.Sprint input)
      {
        var data = Get<Data>();
        if (data.WantsToSprint != input.Wants)
        {
          data.WantsToSprint = input.Wants;
          if (this is Walking)
          {
            UpdateWalkingSpeed();
          }
        }
        return ToSelf();
      }

      public Transition On(in Input.Crouch input)
      {
        var data = Get<Data>();
        data.WantsToCrouch = input.Wants;
        Output(new Output.SetCrouched(input.Wants));
        if (this is Walking)
        {
          UpdateWalkingSpeed();
        }
        return ToSelf();
      }

      protected void UpdateWalkingSpeed()
      {
        var data = Get<Data>();
        Output(new Output.SetSpeedMultiplier(data.WantsToCrouch ? 0.45f : data.WantsToSprint ? 1.7f : 1f));
      }

      public Transition On(in Input.OnGrounded input)
      {
        var data = Get<Data>();
        data.IsGrounded = input.IsGrounded;

        if (!input.IsGrounded)
        {
          return this is Airborne ? ToSelf() : To<Airborne>();
        }

        var moving = data.MoveDirectionX != 0f || data.MoveDirectionZ != 0f;
        if (moving)
        {
          return this is Walking ? ToSelf() : To<Walking>();
        }

        return this is Idle ? ToSelf() : To<Idle>();
      }

      public Transition On(in Input.ToggleFlashlight input)
      {
        var data = Get<Data>();
        data.FlashlightOn = !data.FlashlightOn;
        Output(new Output.SetFlashlight(data.FlashlightOn));
        return ToSelf();
      }

      /// <summary>
      /// Per-tick stamina and footstep handling. Kept on the shared base so no
      /// state (including airborne) can receive an unhandled physics tick.
      /// </summary>
      public Transition On(in Input.PhysicsTick input)
      {
        var data = Get<Data>();
        var player = Get<IPlayerRepo>();
        var delta = (float)input.Delta;

        if (this is Walking)
        {
          var sprinting = data.WantsToSprint && !data.WantsToCrouch;
          if (sprinting)
          {
            player.DrainStamina(delta * 18f);
          }

          _stepTimer += delta * (data.WantsToCrouch ? 0.6f : sprinting ? 1.7f : 1f);
          if (_stepTimer >= 0.55f)
          {
            _stepTimer = 0f;
            Output(new Output.PlayFootstep());
          }
        }
        else if (this is Idle)
        {
          player.RestoreStamina(delta * 12f);
        }

        return ToSelf();
      }

      public Transition On(in Input.Disable input) => To<Disabled>();
    }
  }
}

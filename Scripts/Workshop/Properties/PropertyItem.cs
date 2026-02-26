using System;
using Godot;
using Kubeo.Scripts.Common;
using Kubeo.Scripts.Workshop.Camera;

namespace Kubeo.Scripts.Workshop.Properties
{
    public sealed partial class PropertyItem : Control, IDisposable
    {
        [Export]
        Label PropertyTitle = null!;

        [Export]
        LineEdit StringInput = null!;

        [Export]
        CheckBox BoolInput = null!;

        [Export]
        ColorPickerButton ColorInput = null!;

        [Export]
        LineEdit FloatInput = null!;

        [Export]
        public required LineEdit VecX, VecY, VecZ;

        [Export]
        HSlider HSlider = null!;

        [Export]
        OptionButton OptionsInput = null!;

        public void SetTitle(string newName)
            => PropertyTitle.Text = newName;


        public void Init(ExposedProperty exposedProperty)
        {
            switch (exposedProperty.PropertyValueType)
            {
                case PropertyValueType.Text:
                    {
                        void OnChange(string propertyName)
                        {
                            if (propertyName == PropertyTitle.Text) // ew, I hope I find a better way for this later on
                                Update();
                        }

                        void Update()
                        {
                            StringInput.Text = (string)exposedProperty.Getter.Invoke();
                        }



                        if (exposedProperty.Instance != null)
                        {
                            exposedProperty.Instance.PropertyChanged += OnChange;
                            StringInput.TreeExiting += () =>
                            {
                                exposedProperty.Instance.PropertyChanged -= OnChange;
                            };
                        }

                        Update();
                        StringInput.TextSubmitted += (txt) =>
                        {
                            StringInput.ReleaseFocus();
                            exposedProperty.Setter.Invoke(txt);
                        };
                    }
                    break;

                case PropertyValueType.Boolean:
                    {
                        void Update()
                        {
                            BoolInput.ButtonPressed = (bool)exposedProperty.Getter.Invoke();
                        }

                        void OnChange(string propertyName)
                        {
                            if (propertyName == PropertyTitle.Text) // ew, I hope I find a better way for this later on
                                Update();
                        }

                        if (exposedProperty.Instance != null)
                        {
                            exposedProperty.Instance.PropertyChanged += OnChange;
                            BoolInput.TreeExiting += () =>
                            {
                                exposedProperty.Instance.PropertyChanged -= OnChange;
                            };
                        }

                        Update();
                        BoolInput.Pressed += () => exposedProperty.Setter.Invoke(BoolInput.ButtonPressed);
                    }
                    break;

                case PropertyValueType.Int:
                    {
                        void OnChange(string propertyName)
                        {
                            if (propertyName == PropertyTitle.Text) // ew, I hope I find a better way for this later on
                                Update();
                        }

                        void Update()
                        {
                            int res = (int)exposedProperty.Getter.Invoke();
                            FloatInput.Text = res.ToString();
                        }

                        if (exposedProperty.Instance != null)
                        {
                            exposedProperty.Instance.PropertyChanged += OnChange;

                            FloatInput.TreeExiting += () =>
                            {
                                exposedProperty.Instance.PropertyChanged -= OnChange;
                            };
                        }

                        FloatInput.TextSubmitted += (newTxt) =>
                        {
                            try
                            {
                                int vector31 = int.Parse(newTxt);
                                exposedProperty.Setter.Invoke(vector31);
                            }
                            catch
                            {
                                Update();
                            }
                        };

                        Update();
                        break;
                    }

                case PropertyValueType.Float:
                    {
                        void OnChange(string propertyName)
                        {
                            if (propertyName == PropertyTitle.Text) // ew, I hope I find a better way for this later on
                                Update();
                        }

                        void Update()
                        {
                            float res = (float)exposedProperty.Getter.Invoke();
                            FloatInput.Text = res.ToString();
                        }

                        if (exposedProperty.Instance != null)
                        {
                            exposedProperty.Instance.PropertyChanged += OnChange;

                            FloatInput.TreeExiting += () =>
                            {
                                exposedProperty.Instance.PropertyChanged -= OnChange;
                            };
                        }

                        FloatInput.TextChanged += (newTxt) =>
                        {
                            try
                            {
                                float vector31 = float.Parse(newTxt);
                                exposedProperty.Setter.Invoke(vector31);
                            }
                            catch
                            {
                                Update();
                            }
                        };

                        Update();
                    }
                    break;

                case PropertyValueType.Color:
                    {
                        ColorInput.Color = (Color)exposedProperty.Getter.Invoke();
                        ColorInput.ColorChanged += (newCol) => exposedProperty.Setter.Invoke(newCol);
                    }
                    break;

                case PropertyValueType.Vec3:
                    {
                        void OnChange(string propertyName)
                        {
                            if (propertyName == PropertyTitle.Text) // ew, I hope I find a better way for this later on
                                Update();
                        }

                        void Update()
                        {
                            Vector3 vector3 = (Vector3)exposedProperty.Getter.Invoke();
                            VecX.Text = Math.Round(vector3.X, 3).ToString();
                            VecY.Text = Math.Round(vector3.Y, 3).ToString();
                            VecZ.Text = Math.Round(vector3.Z, 3).ToString();
                        }

                        if (exposedProperty.Instance != null)
                        {
                            exposedProperty.Instance.PropertyChanged += OnChange;

                            VecX.TreeExiting += () =>
                            {
                                exposedProperty.Instance.PropertyChanged -= OnChange;
                            };
                        }

                        void HandleSubmit()
                        {
                            VecX.ReleaseFocus();
                            VecY.ReleaseFocus();
                            VecZ.ReleaseFocus();
                            try
                            {
                                Vector3 vector31 = new(float.Parse(VecX.Text), float.Parse(VecY.Text), float.Parse(VecZ.Text));
                                exposedProperty.Setter.Invoke(vector31);
                            }
                            catch (Exception er)
                            {
                                GD.Print(er.Message);
                                Update();
                            }
                        }

                        Update();

                        VecX.TextSubmitted += (_) => HandleSubmit();
                        VecY.TextSubmitted += (_) => HandleSubmit();
                        VecZ.TextSubmitted += (_) => HandleSubmit();
                    }
                    break;

                case PropertyValueType.Vec2:
                    {

                        void OnChange(string propertyName)
                        {
                            if (propertyName == PropertyTitle.Text) // ew, I hope I find a better way for this later on
                                Update();
                        }

                        void Update()
                        {
                            Vector2 vec2 = (Vector2)exposedProperty.Getter.Invoke();
                            VecX.Text = Math.Round(vec2.X, 3).ToString();
                            VecY.Text = Math.Round(vec2.Y, 3).ToString();
                        }

                        if (exposedProperty.Instance != null)
                        {
                            exposedProperty.Instance.PropertyChanged += OnChange;

                            VecX.TreeExiting += () =>
                            {
                                exposedProperty.Instance.PropertyChanged -= OnChange;
                            };
                        }

                        void HandleSubmit()
                        {
                            VecX.ReleaseFocus();
                            VecY.ReleaseFocus();
                            try
                            {
                                Vector2 vector21 = new(float.Parse(VecX.Text), float.Parse(VecY.Text));
                                exposedProperty.Setter.Invoke(vector21);
                            }
                            catch (Exception er)
                            {
                                GD.Print(er.Message);
                                Update();
                            }
                        }

                        Update();

                        VecX.TextSubmitted += (_) => HandleSubmit();
                        VecY.TextSubmitted += (_) => HandleSubmit();
                    }
                    break;

                case PropertyValueType.Options:
                    {
                        int selectionid = 0;
                        int itemId = 0;
                        foreach (string option in exposedProperty.EnumOptions!)
                        {
                            if (option == exposedProperty.Getter().ToString())
                            {
                                selectionid = itemId;
                            }
                            OptionsInput.AddItem(option, itemId);
                            itemId++;
                        }

                        var popup = OptionsInput.GetPopup();

                        OptionsInput.Selected = selectionid;

                        popup.AboutToPopup += () => MainCamera.Singleton.ForcedPass = true;
                        popup.CloseRequested += () => MainCamera.Singleton.ForcedPass = false;

                        OptionsInput.ItemSelected += (item) =>
                        {
                            try
                            {
                                OptionsInput.ReleaseFocus();
                                exposedProperty.Setter.Invoke(exposedProperty.EnumOptions![item]);
                                MainCamera.Singleton.ForcedPass = false;
                            }
                            catch (Exception er)
                            {
                                GD.Print(er.Message);
                            }
                        };
                    }
                    break;
            }
        }
    }
}
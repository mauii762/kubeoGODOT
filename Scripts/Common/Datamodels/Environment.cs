using System;
using Godot;
using Godot.Collections;
using Kubeo.Scripts.Common.Datamodels.EnvironmentEnums;
using Kubeo.Scripts.Server;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class Environment : Service
    {
        [Export]
        private WorldEnvironment GodotEnvironment = null!;

        public static Environment Singleton { get; private set; } = null!;

        [Export]
        Sky OpenGLSky = null!;

        [Export]
        Sky OpenGLSkyNight = null!;

        [Export]
        Sky VulkanSky = null!;

        [Export]
        Sky VulkanSkyNight = null!;

        private bool isOpenGL = false;

        private bool isNight = false;

        public Environment()
        {
            Properties.Add("Skybox", new ExposedProperty(() => Skybox,
            value =>
            {
                if (!System.Enum.TryParse(value.ToString(), out EnvironmentEnums.SkyMode skyMode))
                {
                    GD.Print("Illegal lookup");
                    return;
                }

                Skybox = skyMode;
            }
            , PropertyValueType.Options, "Sky",
            enumOptions: ["Day", "Night", "Halloween", "FlatColor"]));
            Properties.Add("FlatColor", new ExposedProperty(() => FlatColor, value => FlatColor = (Color)value, PropertyValueType.Color, "Sky"));

            Properties.Add("Fog", new ExposedProperty(() => Fog, value => Fog = (bool)value, PropertyValueType.Boolean, "Volumetric Fog"));
            Properties.Add("FogDensity", new ExposedProperty(() => FogDensity, value => FogDensity = (float)value, PropertyValueType.Float, "Volumetric Fog"));
            Properties.Add("FogColor", new ExposedProperty(() => FogColor, value => FogColor = (Color)value, PropertyValueType.Color, "Volumetric Fog"));

            Properties.Add("IsNight", new ExposedProperty(() => IsNight, value => IsNight = (bool)value, PropertyValueType.Boolean, "Depreciated"));
        }

        private SkyMode skyMode = SkyMode.Day;

        private Color flatColor = new("#000");

        public Color FogColor
        {
            get => GodotEnvironment.Environment.VolumetricFogAlbedo;
            set => GodotEnvironment.Environment.VolumetricFogAlbedo = value;
        }

        public Color FlatColor
        {
            get => flatColor;
            set
            {
                if (Skybox == SkyMode.FlatColor)
                {
                    GodotEnvironment.Environment.BackgroundColor = value;
                }

                flatColor = value;
            }
        }

        public SkyMode Skybox
        {
            get => skyMode;
            set
            {
                skyMode = value;
                switch (value)
                {
                    case SkyMode.Day:
                        {
                            GodotEnvironment.Environment.BackgroundMode = Godot.Environment.BGMode.Sky;
                            if (RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility")
                            {
                                GodotEnvironment.Environment.Sky = OpenGLSky;
                                return;
                            }

                            GodotEnvironment.Environment.Sky = VulkanSky;
                            return;
                        }

                    case SkyMode.Night:
                        {
                            GodotEnvironment.Environment.BackgroundMode = Godot.Environment.BGMode.Sky;
                            if (RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility")
                            {
                                GodotEnvironment.Environment.Sky = OpenGLSkyNight;
                                return;
                            }

                            GodotEnvironment.Environment.Sky = VulkanSkyNight;
                            return;
                        }

                    case SkyMode.FlatColor:
                        {
                            GodotEnvironment.Environment.BackgroundMode = Godot.Environment.BGMode.Color;
                            GodotEnvironment.Environment.BackgroundColor = FlatColor;
                            break;
                        }
                }
            }
        }

        public override void _Ready()
        {
            Singleton = this;
            // TODO: Also delete suns
            if (GameServer.Singleton != null)
            {
                GodotEnvironment.Free();
            }

            if (RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility")
            {
                isOpenGL = true;
                GodotEnvironment.Environment.Sky = OpenGLSky;
            }

            if (OS.GetName() == "iOS" || OS.GetName() == "Android")
            {
                SimplifiedClouds = true;
            }
        }

        public bool SimplifiedClouds
        {
            get
            {
                if (isOpenGL)
                {
                    return true;
                }

                return (bool)(GodotEnvironment.Environment.Sky.SkyMaterial as ShaderMaterial)?.GetShaderParameter("isMobile")!;
            }
            set
            {
                if (isOpenGL)
                {
                    return;
                }

                (GodotEnvironment.Environment.Sky.SkyMaterial as ShaderMaterial)?.SetShaderParameter("isMobile", value);
            }
        }

        public override Dictionary Serialize()
        {
            var dic = base.Serialize();

            dic.Add("IsNight", IsNight);
            dic.Add("Fog", Fog);
            dic.Add("FogDensity", FogDensity);
            return dic;
        }

        public override void Deserialize(Dictionary instanceInfo)
        {
            base.Deserialize(instanceInfo);

            if (instanceInfo.TryGetValue("IsNight", out Variant nightVariant))
            {
                IsNight = nightVariant.AsBool();
            }

            if (instanceInfo.TryGetValue("Fog", out Variant fogVariant))
            {
                Fog = fogVariant.AsBool();
            }
        }

        private bool FogEnabled = false;

        public bool Fog
        {
            get => FogEnabled;
            set
            {
                FogEnabled = value;
                if (RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility")
                {
                    GodotEnvironment.Environment.FogEnabled = value;
                    return;
                }

                GodotEnvironment.Environment.VolumetricFogEnabled = value;
            }
        }

        public float FogDensity
        {
            get
            {
                if (RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility")
                {
                    return GodotEnvironment.Environment.FogDensity;
                }

                return GodotEnvironment.Environment.VolumetricFogDensity;
            }
            set
            {
                if (RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility")
                {
                    GodotEnvironment.Environment.FogDensity = value;
                    return;
                }

                GodotEnvironment.Environment.VolumetricFogDensity = value;
            }
        }

        [Obsolete("Removing in-future | December Update")]
        public bool IsNight
        {
            get => isNight;
            set
            {
                isNight = value;

                if (value)
                {
                    Skybox = SkyMode.Night;
                    return;
                }

                Skybox = SkyMode.Day;
            }
        }
    }
}
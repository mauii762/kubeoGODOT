using System;
using System.Collections.Generic;
using Godot;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Common.Datamodels.Descriptors;
using Kubeo.Scripts.Common.Datamodels.Events;
using Kubeo.Scripts.Common.Datamodels.Proxy;
using MoonSharp.Interpreter;

namespace Kubeo.Scripts.Common
{
    public sealed partial class Scheduler
    {
        public class SchedulerTask
        {
            public required Coroutine Coroutine;
            public double WakeTime = 0.0f;
        }

        private readonly List<SchedulerTask> tasks = [];

        public void Update(double now)
        {
            for (int i = tasks.Count - 1; i >= 0; i--)
            {
                var t = tasks[i];
                if (now >= t.WakeTime)
                {
                    Resume(t.Coroutine);
                    tasks.RemoveAt(i);
                }
            }
        }

        public void Resume(Coroutine co)
        {
            var result = co.Resume();
            if (result.Type == DataType.Number)
            {
                // yielded with wait(n)
                double delay = result.Number;
                tasks.Add(new SchedulerTask { Coroutine = co, WakeTime = Time.GetTicksMsec() / 1000.0 + delay });
            }
        }
    }


    public sealed partial class ScriptsManager : Node
    {
        public static ScriptsManager Singleton { get; set; } = null!;

        private readonly Scheduler scheduler = new();

        public override void _Ready()
        {
            Singleton = this;

            // RunScript("testingscript", @$"return function()
            //         function wait(n) 
            //             return coroutine.yield(n)
            //         end

            //         workspace.Part.Touched:Connect(function(body) 
            //             print(body.Name)
            //         end)

            //     end");
        }

        public override void _Process(double delta)
        {
            scheduler.Update(Time.GetTicksMsec() / 1000.0);
        }

        public void RunScript(string scriptName, string scriptSource)
        {
            var script = new MoonSharp.Interpreter.Script(CoreModules.Preset_SoftSandbox);
            UserData.RegisterType<Instance>(new InstanceDescriptor());
            UserData.RegisterType<LuaEvent>();
            UserData.RegisterType<Vector3>();
            UserData.RegisterType<Vector3Proxy>();
            UserData.RegisterType<Vector2>();
            UserData.RegisterType<Vector2Proxy>();
            UserData.RegisterType<Color>();
            UserData.RegisterType<ColorProxy>();

            script.Globals["print"] = (Action<object>)(obj => GD.Print($"{scriptName}: {obj}"));

            script.Globals["game"] = UserData.Create(GetParent() as Game);
            script.Globals["workspace"] = UserData.Create((GetParent() as Game)?.GetService("Workspace"));

            // Types
            script.Globals["Vector3"] = typeof(Vector3Proxy);
            script.Globals["Vector2"] = typeof(Vector2Proxy);
            script.Globals["Color"] = typeof(ColorProxy);


            try
            {
                DynValue scriptFunction = script.DoString(scriptSource, codeFriendlyName: scriptName);

                DynValue coroutine = script.CreateCoroutine(scriptFunction);

                scheduler.Resume(coroutine.Coroutine);
            }

            catch (InternalErrorException iee)
            {
                GD.Print(iee.DecoratedMessage);
            }

            catch (SyntaxErrorException see)
            {
                GD.Print(see.DecoratedMessage);
            }

            catch (ScriptRuntimeException sre)
            {
                GD.Print(sre.DecoratedMessage);
            }
        }
    }
}
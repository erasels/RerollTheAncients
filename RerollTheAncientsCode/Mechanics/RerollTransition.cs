using Godot;
using MegaCrit.Sts2.Core.Nodes;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics;

/// <summary>
/// Transition when rerolling ancient. Brighten screen and blur curve.
/// </summary>
internal static class RerollTransition
{
    private static readonly Shader Blur = new()
    {
        Code = """
            shader_type canvas_item;
            render_mode unshaded, blend_disabled;
            uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear_mipmap;
            uniform float strength = 0.0;

            void fragment() {
                vec3 scene = textureLod(screen, SCREEN_UV, 4.0 * strength).rgb;
                COLOR = vec4(mix(scene, vec3(1.0), 0.08 * strength), 1.0);
            }
            """
    };

    internal static async Task Play(Func<Task> enterRoom)
    {
        if (NRun.Instance is not { } run)
        {
            await enterRoom();
            return;
        }

        var layer = new CanvasLayer { Layer = 100 };
        run.AddChild(layer);
        try
        {
            layer.AddChild(new BackBufferCopy { CopyMode = BackBufferCopy.CopyModeEnum.Viewport });
            var material = new ShaderMaterial { Shader = Blur };
            var overlay = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Stop };
            layer.AddChild(overlay);
            overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

            await Ramp(0f, 1f);
            await enterRoom();
            await Ramp(1f, 0f);

            async Task Ramp(float from, float to)
            {
                var tween = layer.CreateTween()
                    .SetTrans(Tween.TransitionType.Sine)
                    .SetEase(Tween.EaseType.InOut);
                tween.TweenMethod(Callable.From<float>(value => material.SetShaderParameter("strength", value)), from, to, 0.75);
                await layer.ToSignal(tween, Tween.SignalName.Finished);
            }
        }
        finally
        {
            if (GodotObject.IsInstanceValid(layer))
                layer.QueueFree();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UtilityAI.Runtime.Actions;
using UtilityAI.Runtime.Components;
using UtilityAI.Runtime.Considerations;
using UtilityAI.Runtime.Core;
using UtilityAI.Runtime.Data;

namespace UtilityAI.Samples.SampleScene
{
    /// <summary>
    /// Builds a runtime 4-behavior Survival Guard <see cref="UtilityBrainAsset"/> and provides
    /// interactive Play Mode sliders to watch <see cref="UtilityAIAgent"/> switch behaviors live.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(UtilityAIAgent))]
    public sealed class UtilityAISampleSceneController : MonoBehaviour
    {
        private UtilityAIAgent _agent;
        private UtilityBrainAsset _brain;
        private string _activeBehavior = "(initializing)";

        private void OnEnable()
        {
            ApplyActiveRenderPipelineDefaultMaterial();
        }

        private void Awake()
        {
            ApplyActiveRenderPipelineDefaultMaterial();
            if (!Application.isPlaying) return;
            _agent = GetComponent<UtilityAIAgent>();

            _brain = BuildRuntimeBrain();
            _agent.onBehaviorChanged.AddListener(id => _activeBehavior = id);
            _agent.InitializeRunner(_brain);

            _agent.Blackboard.SetFloat("Health", 85f);
            _agent.Blackboard.SetFloat("Ammo", 24f);
            _agent.Blackboard.SetBool("HasTarget", true);
        }

        private void OnDestroy()
        {
            if (!Application.isPlaying) return;
            if (_brain != null) Destroy(_brain);
        }

        private static UtilityBrainAsset BuildRuntimeBrain()
        {
            var brain = ScriptableObject.CreateInstance<UtilityBrainAsset>();
            brain.Description = "Runtime sample guard brain with Attack, Heal, Flee, and Patrol behaviors.";
            brain.InertiaBonus = 0.08f;
            brain.MinSwitchDelta = 0.03f;
            brain.EvaluationInterval = 0.2f;

            brain.Behaviors.Add(new UtilityBehaviorDefinition
            {
                Id = "attack",
                DisplayName = "Attack Target",
                Weight = 1.0f,
                Considerations = new List<UtilityConsiderationBase>
                {
                    new BlackboardBoolConsideration { Label = "HasTarget", Key = "HasTarget", ExpectedValue = true, CanVeto = true },
                    new BlackboardFloatConsideration { Label = "Ammo", Key = "Ammo", MinValue = 0f, MaxValue = 30f, Curve = ResponseCurve.Logistic(10f, 0.2f) },
                    new BlackboardFloatConsideration { Label = "Health", Key = "Health", MinValue = 0f, MaxValue = 100f, Curve = ResponseCurve.Logistic(8f, 0.35f) }
                },
                Action = new DeltaBlackboardFloatAction { DisplayNameOverride = "FireBurst", Key = "Ammo", RatePerSecond = -3f, MinValue = 0f, MaxValue = 30f }
            });

            brain.Behaviors.Add(new UtilityBehaviorDefinition
            {
                Id = "heal",
                DisplayName = "Recover Health",
                Weight = 1.15f,
                Considerations = new List<UtilityConsiderationBase>
                {
                    new BlackboardFloatConsideration { Label = "LowHealth", Key = "Health", MinValue = 0f, MaxValue = 100f, Curve = ResponseCurve.Polynomial(2.2f, invert: true) }
                },
                Action = new DeltaBlackboardFloatAction { DisplayNameOverride = "Heal", Key = "Health", RatePerSecond = 12f, MinValue = 0f, MaxValue = 100f }
            });

            brain.Behaviors.Add(new UtilityBehaviorDefinition
            {
                Id = "flee",
                DisplayName = "Flee Threat",
                Weight = 1.25f,
                Considerations = new List<UtilityConsiderationBase>
                {
                    new BlackboardBoolConsideration { Label = "HasTarget", Key = "HasTarget", ExpectedValue = true, CanVeto = true },
                    new BlackboardFloatConsideration { Label = "CriticalHealth", Key = "Health", MinValue = 0f, MaxValue = 100f, Curve = ResponseCurve.Logistic(-14f, 0.25f) }
                },
                Action = new LogDebugAction { DisplayNameOverride = "Retreat", Message = "[UtilityAISample] Retreating to cover!" }
            });

            brain.Behaviors.Add(new UtilityBehaviorDefinition
            {
                Id = "patrol",
                DisplayName = "Patrol Area",
                Weight = 0.35f,
                Considerations = new List<UtilityConsiderationBase>
                {
                    new ConstantConsideration { Label = "Baseline", Value = 0.6f, CanVeto = false }
                },
                Action = new WaitAction { DisplayNameOverride = "Patrol", Duration = 2f }
            });

            return brain;
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || _agent == null || _agent.Blackboard == null) return;
            var bb = _agent.Blackboard;
            float health = bb.GetFloat("Health");
            float ammo = bb.GetFloat("Ammo");
            bool hasTarget = bb.GetBool("HasTarget");

            GUILayout.BeginArea(new Rect(16f, 16f, 360f, 215f), "UtilityAI Sample Scene", GUI.skin.window);
            GUILayout.Label($"Active Behavior: {_activeBehavior}");
            GUILayout.Space(6f);

            GUILayout.Label($"Health: {health:F0}");
            float newHealth = GUILayout.HorizontalSlider(health, 0f, 100f);
            if (!Mathf.Approximately(newHealth, health)) bb.SetFloat("Health", newHealth);

            GUILayout.Label($"Ammo: {ammo:F0}");
            float newAmmo = GUILayout.HorizontalSlider(ammo, 0f, 30f);
            if (!Mathf.Approximately(newAmmo, ammo)) bb.SetFloat("Ammo", newAmmo);

            bool newHasTarget = GUILayout.Toggle(hasTarget, " Has Target Visible");
            if (newHasTarget != hasTarget) bb.SetBool("HasTarget", newHasTarget);

            GUILayout.EndArea();
        }

        private static void ApplyActiveRenderPipelineDefaultMaterial()
        {
            var rp = GraphicsSettings.currentRenderPipeline ?? GraphicsSettings.defaultRenderPipeline;
            if (rp == null || rp.defaultMaterial == null) return;
            foreach (var renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (renderer.sharedMaterial == null ||
                    renderer.sharedMaterial.name == "Default-Material" ||
                    renderer.sharedMaterial.shader == null ||
                    renderer.sharedMaterial.shader.name == "Hidden/InternalErrorShader")
                {
                    renderer.sharedMaterial = rp.defaultMaterial;
                }
            }
        }
    }
}

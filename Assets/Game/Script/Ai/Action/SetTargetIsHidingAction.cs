using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
 
[Serializable, GeneratePropertyBag]
[NodeDescription(name: "SetTargetIsHiding", story: "Set [TargetIsHiding] from [AI]", category: "Action", id: "644a833b22719a39b815a64ef9560c41")]
public partial class SetTargetIsHidingAction : Action
{
    [SerializeReference] public BlackboardVariable<Vector3> TargetIsHiding;
    [SerializeReference] public BlackboardVariable<GhostAIController> AI;
    protected override Status OnStart()
    {
        return Status.Running;
    }
 
    protected override Status OnUpdate()
    {
        // Jika tidak ada reference ke AI Controller,
        // atau SightPerception maka langsung kembalikan status gagal
        if (AI.Value == null || AI.Value.SightPerception == null)
        {
            return Status.Failure;
        }
        // Mengisikan nilai variable dengan LastSeenPosition
        // dari module SightPerception yang diakses dari AI Controller
        TargetIsHiding.Value = AI.Value.SightPerception.LastSeenPosition;
        // Setelah selesai mengisikan nilai variable TargetIsHiding
        // maka kembalikan status success dan lanjut ke node berikutnya
        return Status.Success;
    }
 
    protected override void OnEnd()
    {
    }
}
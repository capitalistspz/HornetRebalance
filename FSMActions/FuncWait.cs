using System;
using HutongGames.PlayMaker;
using UnityEngine;

namespace Rebalance.FSMActions;

public class FuncWait : FsmStateAction
{
    [RequiredField] public Func<float> determiner = null!;

    [HutongGames.PlayMaker.Tooltip("Event to send after the specified time.")]
    public FsmEvent? finishEvent;

    [HutongGames.PlayMaker.Tooltip("Ignore TimeScale. E.g., if the game is paused using Scale Time.")]
    public bool realTime;

    private float startTime;

    private float targetTime;

    private float timer;


    public override void Reset()
    {
        finishEvent = null;
        realTime = false;
    }

    public override void OnEnter()
    {
        var time = determiner();
        if (time <= 0f)
        {
            Fsm.Event(finishEvent);
            Finish();
        }
        else
        {
            startTime = FsmTime.RealtimeSinceStartup;
            timer = 0f;
            targetTime = time;
        }
    }

    public override void OnUpdate()
    {
        if (realTime)
            timer = FsmTime.RealtimeSinceStartup - startTime;
        else
            timer += Time.deltaTime;
        if (timer >= targetTime)
        {
            Finish();
            if (finishEvent != null) Fsm.Event(finishEvent);
        }
    }
}
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Timer
{
    private float baseTarget;
    private float target;
    private float counter;
    private float variance;

    public Timer(float target, float variance)
    {
        this.baseTarget = target;
        this.variance = variance;
        setTarget();
        counter = 0f;
    }

    public void updateTime(float time)
    {
        counter += time;
        if (counter >= target)
        {
            TargetReached?.Invoke(this, EventArgs.Empty);
            setTarget();
            counter = 0f;
        }
    }

    public void completeTimer()
    {
        // Instantly complete the timer
        updateTime(target);
    }

    private void setTarget()
    {
        target = UnityEngine.Random.Range(baseTarget - variance, baseTarget + variance);
    }

    public event EventHandler TargetReached;
}

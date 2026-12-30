using System;
using System.Reflection;
using NUnit.Framework;
using SalvageRun.Orbit;
using UnityEngine;

namespace SalvageRun.Tests
{
    public class CockpitCruiseTests
    {
        const BindingFlags Local = BindingFlags.NonPublic | BindingFlags.Instance;
        object cruise;
        Action<float,bool,bool,float> step;
        Func<int,float> pendulum;
        T Value<T>(string name) => (T)cruise.GetType().GetProperty(name, Local).GetValue(cruise);
        float Read(string name) => Value<float>(name);

        [SetUp]
        public void StartBridge()
        {
            var type = typeof(SweepHud).GetField("Cruise", Local).FieldType;
            cruise = Activator.CreateInstance(type, true);
            step = (Action<float,bool,bool,float>)type.GetMethod("Step", Local)
                .CreateDelegate(typeof(Action<float,bool,bool,float>), cruise);
            pendulum = (Func<int,float>)type.GetMethod("Pendulum", Local)
                .CreateDelegate(typeof(Func<int,float>), cruise);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void CruiseCorrectsOncePerPulseAndAlternatesWithoutSpinning(int fps)
        {
            int pulses = 0;
            float peak = 0, swing = 0;
            for (int i=0; i<30*fps; i++)
            {
                step(1f/fps, true, true, 1);
                peak = Mathf.Max(peak, Mathf.Abs(Read("Roll")));
                swing = Mathf.Max(swing, Mathf.Abs(pendulum(3)));
                if (!Value<bool>("FireJet")) continue;
                if (pulses==0) Assert.That(Read("Seconds"), Is.EqualTo(5.1f).Within(.04f));
                Assert.That(Read("Direction"), Is.EqualTo(pulses++==0 ? 1f : -1f));
            }
            Assert.That(pulses, Is.EqualTo(2));
            Assert.That(peak, Is.InRange(1.15f,2.1f));
            Assert.That(swing, Is.InRange(2f,8.5f));
        }

        [Test]
        public void PausingDuringTrimFreezesPoseAndDoesNotQueueSound()
        {
            for (int i=0; i<54; i++) step(.1f,true,true,1);
            float t=Read("Seconds"), angle=Read("Roll"), travel=Read("Passage");
            Assert.That(Read("Jet"), Is.Positive);
            for (int i=0; i<100; i++)
            {
                step(.1f,true,false,1);
                Assert.That(Value<bool>("FireJet") || Value<bool>("Click"), Is.False);
            }
            Assert.That(Read("Seconds"), Is.EqualTo(t));
            Assert.That(Read("Roll"), Is.EqualTo(angle));
            Assert.That(Read("Passage"), Is.EqualTo(travel));
        }

        [TestCase(true,0f)]
        [TestCase(false,1f)]
        public void ReduceMotionOrLeavingBridgeRemovesVisiblePoseImmediately(bool bridge,float weight)
        {
            for (int i=0; i<55; i++) step(.1f,true,true,1);
            Assert.That(Mathf.Abs(Read("Roll")), Is.GreaterThan(.5f));
            step(.01f,bridge,bridge,weight);
            Assert.That(Read("Motion"), Is.Zero);
            Assert.That(Read("Roll"), Is.Zero);
            Assert.That(Value<Vector2>("Offset"), Is.EqualTo(Vector2.zero));
            Assert.That(pendulum(1), Is.Zero);
            if (!bridge)
            {
                Assert.That(Read("Jet"), Is.Zero);
                for (int i=0; i<40; i++) { step(.1f,true,true,1); Assert.That(Value<bool>("FireJet"), Is.False); }
            }
        }
    }
}

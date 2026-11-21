using System;
using System.Linq;
using NUnit.Framework;
using RingToss.Application;
using RingToss.Core;

namespace RingToss.Tests
{
    public sealed class RiversideTests
    {
        [TestCase(0,5.96)] [TestCase(1,5.64)] [TestCase(2,5.96)]
        [TestCase(3,7.46)] [TestCase(4,7.32)] [TestCase(5,7.46)]
        public void APointedBearingAndMeasuredPullCanReachEachPrize(int slot,double speed)
        {
            var target=Rules3D.SlotPosition(slot);
            var input=ThrowGesture.Read(target.X,target.Z,(speed-4)/8*ThrowGesture.FullPull,45);
            var result=new Flight3D(input,StageSession.CreatePrototype3D("field").Slots.ToArray());
            while(result.State==FlightState.Flying)result.Step();
            Assert.AreEqual(slot,result.HitSlotIndex);
            Assert.That((ThrowGesture.FreeLanding(input)-result.Position).Length,Is.LessThan(1e-8));
        }
        [Test]
        public void PullAndBearingAreBoundedAndGuideDoesNotSnap()
        {
            Assert.AreEqual(12,ThrowGesture.Read(80,1,2,45).Speed);
            Assert.AreEqual(30,ThrowGesture.Read(80,1,2,45).AzimuthDegrees);
            Assert.AreEqual(4,ThrowGesture.Read(0,5,-1,45).Speed);
            var p=ThrowGesture.FreeLanding(ThrowGesture.Read(.67,3.4,.082,45));
            Assert.That(p.X,Is.GreaterThan(.5).And.LessThan(.8));
        }
        [Test]
        public void FanAssistedCatchReturnsOneRingThroughTheLiveFlightOnly()
        {
            var stage=StageSession.CreatePrototype3D("trick");stage.OpenStage("open");
            stage.Launch3D(new ThrowInput3D(-25.25,45,5.96),"get-fan");
            while(stage.Phase==StagePhase.Flying)stage.Step();
            Assert.AreEqual(7,stage.RingsRemaining);
            stage.Retain("install");
            stage.Launch3D(new ThrowInput3D(-18.5,45,6.96),"bank");
            Assert.AreEqual(6,stage.RingsRemaining);
            while(stage.Phase==StagePhase.Flying)stage.Step();
            Assert.AreEqual(3,stage.LastFlight3D.HitSlotIndex);
            Assert.AreEqual(1,stage.AssistedHits); Assert.AreEqual(7,stage.RingsRemaining);
            Assert.AreEqual(2,stage.LongestStreak);
            var copy=stage.CreateReplayLastThrow3D();
            while(copy.State==FlightState.Flying)copy.Step();
            stage.Step(); stage.Cash("sale"); stage.Cash("sale");
            Assert.AreEqual(7,stage.RingsRemaining);
            Assert.AreEqual(1,stage.AssistedHits);
            Assert.AreEqual(Rules.Price(ObjectKind.Board),stage.StageReceipts);
        }
    }
}

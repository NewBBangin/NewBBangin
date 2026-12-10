using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class SpeedLineChecks
{
    // A missing stop transition, FOV write, or inward particle placement must fail these checks.
    [MenuItem("Tools/Boost Speed Lines/Run Behavioral Checks")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Run checks outside Play mode.");
        Type type = Type.GetType("BoostSpeedLines.BoostSpeedLinesEffect, Assembly-CSharp");
        if (type == null) throw new Exception("FAIL: The boost speed-line effect is not implemented.");
        GameObject cameraObject = new GameObject("Test Camera", typeof(Camera));
        Camera camera = cameraObject.GetComponent<Camera>();
        GameObject root = new GameObject("Test Speed Lines", typeof(ParticleSystem));
        root.transform.SetParent(camera.transform, false);
        var effect = root.AddComponent(type);
        var system = root.GetComponent<ParticleSystem>();
        var main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.simulationSpeed = 0;
        main.startSize3D = true;
        main.maxParticles = 64;
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        Set(type, effect, "targetCamera", camera);
        Set(type, effect, "particles", system);
        MethodInfo tick = type.GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic);
        if (tick == null) throw new Exception("FAIL: Missing runtime simulation.");
        Action<float> step = dt => tick.Invoke(effect, new object[] { dt });
        Action<string> call = name => type.GetMethod(name).Invoke(effect, null);
        var buffer = new ParticleSystem.Particle[64];
        try
        {
            step(0.5f);
            Require(system.particleCount == 0, "Idle effect must not emit.");
            foreach (float aspect in new[] { 1.0f, 16f / 9f, 21f / 9f })
            foreach (float fov in new[] { 45f, 60f, 80f })
            {
                camera.aspect = aspect;
                camera.fieldOfView = fov;
                call("PlayBoost");
                int peak = 0;
                for (int frame = 0; frame < 120; frame++)
                {
                    step(1f / 60f);
                    int count = system.GetParticles(buffer);
                    peak = Mathf.Max(peak, count);
                    Require(count <= 48, "Particle count must remain bounded.");
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 viewport = camera.WorldToViewportPoint(root.transform.TransformPoint(buffer[i].position));
                        Require(viewport.z > camera.nearClipPlane, "Particle must be in front of the camera.");
                        Require(Mathf.Abs(viewport.x - .5f) > .30f || Mathf.Abs(viewport.y - .5f) > .30f,
                            "Particles must keep the central 60% clear at every FOV/aspect.");
                    }
                }
                Require(peak > 2, "Active boost must visibly emit.");
                Require(Mathf.Approximately(camera.fieldOfView, fov), "Effect must not overwrite camera FOV.");
                call("StopBoost");
                for (int frame = 0; frame < 90; frame++) step(1f / 60f);
                Require(system.particleCount == 0, "Stopping must leave no stuck particles.");
            }
            type.GetMethod("PlayBoostForSeconds").Invoke(effect, new object[] { .2f });
            for (int frame = 0; frame < 120; frame++) step(1f / 60f);
            Require(system.particleCount == 0, "Timed boost must stop by itself.");
            call("PlayBoost");
            for (int i = 0; i < 30; i++) step(1f / 60f);
            type.GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(effect, null);
            Require(system.particleCount == 0, "Disabling must clear particles.");
            Debug.Log("SPEED_LINE_CHECKS_PASSED: idle, emission, center-safe placement, 9 FOV/aspect combinations, bounded count, no FOV mutation, fade-out, timed stop, disable cleanup.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }
    }

    private static void Set(Type type, object instance, string name, object value)
    {
        type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception("FAIL: " + message);
    }
}

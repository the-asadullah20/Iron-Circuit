using UnityEngine;

/// <summary>
/// Shared fighter physics defaults. One material, reused, so fighters do not allocate a new
/// physics material every time a scene loads.
/// </summary>
public static class FighterPhysics
{
    static PhysicsMaterial2D _frictionless;

    public static PhysicsMaterial2D Frictionless
    {
        get
        {
            if (_frictionless == null)
            {
                _frictionless = new PhysicsMaterial2D("FighterFrictionless")
                {
                    friction = 0f,
                    bounciness = 0f
                };
            }
            return _frictionless;
        }
    }

    public static void ConfigureBody(Rigidbody2D body, float gravityScale)
    {
        if (body == null) return;
        body.gravityScale = gravityScale;
        body.sharedMaterial = Frictionless;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.sharedMaterial = Frictionless;
    }
}

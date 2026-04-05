using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThePale.Spawner
{
    /// <summary>
    /// Utility class for working with terrain - snapping objects, sampling height, etc.
    /// </summary>
    public static class TerrainUtility
    {
        static readonly RaycastHit[] s_raycastHits = new RaycastHit[48];

        /// <summary>
        /// Terrain tile whose bounds contain this world XZ (for multi-tile / procedural maps).
        /// </summary>
        public static Terrain ResolveTerrainAt(Vector3 worldPosition)
        {
            Terrain[] terrains = Terrain.activeTerrains;
            if (terrains != null && terrains.Length > 0)
            {
                for (int i = 0; i < terrains.Length; i++)
                {
                    Terrain t = terrains[i];
                    if (t == null || t.terrainData == null) continue;
                    if (ContainsXZ(t, worldPosition))
                        return t;
                }
            }

            Terrain active = Terrain.activeTerrain;
            if (active != null && active.terrainData != null && ContainsXZ(active, worldPosition))
                return active;

            return null;
        }

        static bool ContainsXZ(Terrain terrain, Vector3 worldPosition)
        {
            Vector3 o = terrain.transform.position;
            Vector3 s = terrain.terrainData.size;
            return worldPosition.x >= o.x && worldPosition.x <= o.x + s.x &&
                   worldPosition.z >= o.z && worldPosition.z <= o.z + s.z;
        }

        /// <summary>
        /// World-space surface Y at XZ. Uses <see cref="Terrain.SampleHeight"/> (heightfield), not arbitrary colliders.
        /// </summary>
        public static bool TrySampleTerrainWorldY(Vector3 worldXZ, out float worldY)
        {
            worldY = worldXZ.y;
            Terrain t = ResolveTerrainAt(worldXZ);
            if (t == null) return false;
            worldY = t.SampleHeight(new Vector3(worldXZ.x, 0f, worldXZ.z));
            return true;
        }

        /// <summary>
        /// Snap a position to the terrain surface below it.
        /// </summary>
        /// <param name="position">World position to snap</param>
        /// <param name="yOffset">Additional Y offset from terrain surface</param>
        /// <param name="maxRayDistance">How far up to start the raycast</param>
        /// <returns>Snapped position, or original if no terrain found</returns>
        public static Vector3 SnapToTerrain(Vector3 position, float yOffset = 0f, float maxRayDistance = 2000f)
        {
            if (TrySampleTerrainWorldY(position, out float y))
                return new Vector3(position.x, y + yOffset, position.z);

            // No heightfield tile: raycast and take the first TerrainCollider hit (not buildings / props)
            Vector3 rayOrigin = position + Vector3.up * maxRayDistance;
            int n = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, s_raycastHits, maxRayDistance * 2f, ~0, QueryTriggerInteraction.Ignore);
            if (n > 0)
            {
                Array.Sort(s_raycastHits, 0, n, RaycastHitDistanceComparer.Instance);
                for (int i = 0; i < n; i++)
                {
                    Collider c = s_raycastHits[i].collider;
                    if (c is TerrainCollider || c.GetComponent<Terrain>() != null)
                        return new Vector3(position.x, s_raycastHits[i].point.y + yOffset, position.z);
                }
            }

            Debug.LogWarning($"[TerrainUtility] Could not find terrain at {position}");
            return position;
        }

        sealed class RaycastHitDistanceComparer : IComparer<RaycastHit>
        {
            public static readonly RaycastHitDistanceComparer Instance = new RaycastHitDistanceComparer();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        /// <summary>
        /// Snap a transform to terrain and optionally align to slope.
        /// </summary>
        /// <param name="transform">Transform to snap</param>
        /// <param name="yOffset">Y offset from surface</param>
        /// <param name="alignToSlope">If true, rotates to match terrain normal</param>
        public static void SnapTransformToTerrain(Transform transform, float yOffset = 0f, bool alignToSlope = false)
        {
            Vector3 p = transform.position;
            if (TrySampleTerrainWorldY(p, out float y))
            {
                transform.position = new Vector3(p.x, y + yOffset, p.z);
                if (alignToSlope)
                    ApplyTerrainSlopeRotation(transform, transform.position);
                return;
            }

            Vector3 rayOrigin = p + Vector3.up * 2000f;
            int hits = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, s_raycastHits, 4000f, ~0, QueryTriggerInteraction.Ignore);
            if (hits > 0)
            {
                Array.Sort(s_raycastHits, 0, hits, RaycastHitDistanceComparer.Instance);
                for (int i = 0; i < hits; i++)
                {
                    Collider c = s_raycastHits[i].collider;
                    if (c is TerrainCollider || c.GetComponent<Terrain>() != null)
                    {
                        RaycastHit hit = s_raycastHits[i];
                        transform.position = new Vector3(p.x, hit.point.y + yOffset, p.z);
                        if (alignToSlope)
                        {
                            Vector3 forward = Vector3.Cross(transform.right, hit.normal);
                            if (forward != Vector3.zero)
                                transform.rotation = Quaternion.LookRotation(forward, hit.normal);
                        }
                        return;
                    }
                }
            }
        }

        static void ApplyTerrainSlopeRotation(Transform transform, Vector3 worldSamplePoint)
        {
            Vector3 normal = GetTerrainNormal(worldSamplePoint);
            Vector3 forward = Vector3.Cross(transform.right, normal);
            if (forward != Vector3.zero)
                transform.rotation = Quaternion.LookRotation(forward, normal);
        }

        /// <summary>
        /// Get terrain height at a world position.
        /// </summary>
        public static float GetTerrainHeight(Vector3 position)
        {
            Vector3 snapped = SnapToTerrain(position);
            return snapped.y;
        }

        /// <summary>
        /// Get terrain normal at a world position.
        /// </summary>
        public static Vector3 GetTerrainNormal(Vector3 position)
        {
            Terrain terrain = ResolveTerrainAt(position);
            if (terrain != null && terrain.terrainData != null)
            {
                TerrainData data = terrain.terrainData;
                Vector3 terrainPos = terrain.transform.position;
                float normX = (position.x - terrainPos.x) / data.size.x;
                float normZ = (position.z - terrainPos.z) / data.size.z;
                if (normX >= 0f && normX <= 1f && normZ >= 0f && normZ <= 1f)
                    return data.GetInterpolatedNormal(normX, normZ);
            }

            Vector3 rayOrigin = position + Vector3.up * 2000f;
            int n = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, s_raycastHits, 4000f, ~0, QueryTriggerInteraction.Ignore);
            if (n > 0)
            {
                Array.Sort(s_raycastHits, 0, n, RaycastHitDistanceComparer.Instance);
                for (int i = 0; i < n; i++)
                {
                    Collider c = s_raycastHits[i].collider;
                    if (c is TerrainCollider || c.GetComponent<Terrain>() != null)
                        return s_raycastHits[i].normal;
                }
            }

            return Vector3.up;
        }

        /// <summary>
        /// Check if a position is on relatively flat terrain.
        /// </summary>
        /// <param name="position">Position to check</param>
        /// <param name="maxSlopeAngle">Maximum angle from horizontal to consider "flat"</param>
        public static bool IsFlatTerrain(Vector3 position, float maxSlopeAngle = 30f)
        {
            Vector3 normal = GetTerrainNormal(position);
            float angle = Vector3.Angle(normal, Vector3.up);
            return angle <= maxSlopeAngle;
        }

        /// <summary>
        /// Find a flat spot near a position.
        /// </summary>
        /// <param name="center">Center to search from</param>
        /// <param name="searchRadius">How far to search</param>
        /// <param name="maxSlopeAngle">Max slope to accept</param>
        /// <param name="attempts">Number of random attempts</param>
        /// <returns>A flat position, or center if none found</returns>
        public static Vector3 FindFlatSpot(Vector3 center, float searchRadius, float maxSlopeAngle = 30f, int attempts = 20)
        {
            // First check center
            if (IsFlatTerrain(center, maxSlopeAngle))
                return SnapToTerrain(center);

            // Random search
            for (int i = 0; i < attempts; i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * searchRadius;
                Vector3 testPos = center + new Vector3(offset.x, 0, offset.y);

                if (IsFlatTerrain(testPos, maxSlopeAngle))
                    return SnapToTerrain(testPos);
            }

            // Fallback to center
            return SnapToTerrain(center);
        }

        /// <summary>
        /// Snap all children of a transform to terrain.
        /// Useful for snapping an entire spawned village.
        /// </summary>
        public static void SnapChildrenToTerrain(Transform parent, float yOffset = 0f, bool alignToSlope = false)
        {
            foreach (Transform child in parent)
            {
                SnapTransformToTerrain(child, yOffset, alignToSlope);
            }
        }

        /// <summary>
        /// Check if there's clear space (no colliders) at a position.
        /// </summary>
        /// <param name="position">Position to check</param>
        /// <param name="radius">Radius to check for obstacles</param>
        /// <param name="ignoreLayers">Layers to ignore</param>
        public static bool IsClearSpace(Vector3 position, float radius, int ignoreLayers = 0)
        {
            int mask = ~ignoreLayers;
            Collider[] colliders = Physics.OverlapSphere(position, radius, mask);
            
            // Filter out terrain colliders
            foreach (var col in colliders)
            {
                if (col.GetComponent<Terrain>() == null && 
                    col.GetComponent<TerrainCollider>() == null)
                {
                    return false;
                }
            }

            return true;
        }
    }
}

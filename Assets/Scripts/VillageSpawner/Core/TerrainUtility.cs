using UnityEngine;

namespace ThePale.Spawner
{
    /// <summary>
    /// Utility class for working with terrain - snapping objects, sampling height, etc.
    /// </summary>
    public static class TerrainUtility
    {
        /// <summary>
        /// Snap a position to the terrain surface below it.
        /// </summary>
        /// <param name="position">World position to snap</param>
        /// <param name="yOffset">Additional Y offset from terrain surface</param>
        /// <param name="maxRayDistance">How far up to start the raycast</param>
        /// <returns>Snapped position, or original if no terrain found</returns>
        public static Vector3 SnapToTerrain(Vector3 position, float yOffset = 0f, float maxRayDistance = 1000f)
        {
            // Cast ray downward from above
            Vector3 rayOrigin = position + Vector3.up * maxRayDistance;
            
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, maxRayDistance * 2f, GetTerrainMask()))
            {
                return new Vector3(position.x, hit.point.y + yOffset, position.z);
            }

            // Fallback: try Unity Terrain directly
            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                float terrainHeight = terrain.SampleHeight(position) + terrain.transform.position.y;
                return new Vector3(position.x, terrainHeight + yOffset, position.z);
            }

            Debug.LogWarning($"[TerrainUtility] Could not find terrain at {position}");
            return position;
        }

        /// <summary>
        /// Snap a transform to terrain and optionally align to slope.
        /// </summary>
        /// <param name="transform">Transform to snap</param>
        /// <param name="yOffset">Y offset from surface</param>
        /// <param name="alignToSlope">If true, rotates to match terrain normal</param>
        public static void SnapTransformToTerrain(Transform transform, float yOffset = 0f, bool alignToSlope = false)
        {
            Vector3 rayOrigin = transform.position + Vector3.up * 500f;

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 1000f, GetTerrainMask()))
            {
                // Set position
                transform.position = new Vector3(transform.position.x, hit.point.y + yOffset, transform.position.z);

                // Align to slope if requested
                if (alignToSlope)
                {
                    // Keep the object's forward direction but align up to terrain normal
                    Vector3 forward = Vector3.Cross(transform.right, hit.normal);
                    if (forward != Vector3.zero)
                    {
                        transform.rotation = Quaternion.LookRotation(forward, hit.normal);
                    }
                }
            }
            else
            {
                // Fallback to Unity Terrain
                Terrain terrain = Terrain.activeTerrain;
                if (terrain != null)
                {
                    float height = terrain.SampleHeight(transform.position) + terrain.transform.position.y;
                    transform.position = new Vector3(transform.position.x, height + yOffset, transform.position.z);

                    if (alignToSlope)
                    {
                        Vector3 normal = GetTerrainNormal(transform.position);
                        Vector3 forward = Vector3.Cross(transform.right, normal);
                        if (forward != Vector3.zero)
                        {
                            transform.rotation = Quaternion.LookRotation(forward, normal);
                        }
                    }
                }
            }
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
            Vector3 rayOrigin = position + Vector3.up * 500f;

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 1000f, GetTerrainMask()))
            {
                return hit.normal;
            }

            // Fallback to Unity Terrain
            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                TerrainData data = terrain.terrainData;
                Vector3 terrainPos = terrain.transform.position;
                
                // Convert world position to terrain-local normalized coordinates
                float normX = (position.x - terrainPos.x) / data.size.x;
                float normZ = (position.z - terrainPos.z) / data.size.z;
                
                return data.GetInterpolatedNormal(normX, normZ);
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
                Vector2 offset = Random.insideUnitCircle * searchRadius;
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
        /// Get layer mask for terrain raycasting.
        /// </summary>
        private static int GetTerrainMask()
        {
            // Default: everything except Ignore Raycast
            // You might want to customize this to only hit terrain layers
            int mask = ~0; // All layers
            mask &= ~(1 << 2); // Ignore "Ignore Raycast" layer
            return mask;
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

using UnityEngine;

namespace Area404
{
    /// <summary>
    /// For components that keep world positions (patrol points, spots, a position remembered in Awake).
    /// Every room scene is built around the origin; the facility loads the rooms next to the current one
    /// moved to their place on the map (see <see cref="FacilityDirector"/>). Right after such a move, before
    /// any Start runs, each of these gets the distance the room moved and moves its positions along.
    /// Positions kept in local space (relative to a parent) need nothing.
    /// </summary>
    public interface IRoomShiftable
    {
        void OnRoomShifted(Vector3 delta);
    }
}

using UnityEngine;

namespace RiseOn.Outline2D {
    /// <summary>
    /// An outline around the merged silhouette of a group of targets, whatever draws it.<br/>
    /// The silhouette is captured in the outline's own local space, so the group must stay rigid relative to the outline until the next call that sets its targets.
    /// </summary>
    public interface IOutline {
        /// <summary>Color of the outline; its alpha is the outline's opacity. Applies at once, no new capture.</summary>
        Color Color { get; set; }

        /// <summary>
        /// Controls what captures cost and when they run.<br/>
        /// A new resolution or quality takes a new capture; frequency and latency apply from the next one.
        /// </summary>
        OutlinePerformanceProfile Performance { get; set; }
    }
}
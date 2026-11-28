# Street walking pairs

Ambient street traffic now forms transient pairs without adding population or save data.
Within a building's crowd, the first two of each three walkers may pair; nearby singles
from separate buildings can also pair on the same route. Unsupported non-humanoid rigs
remain solo. Manually placed characters, immigrants, children and vehicles are excluded.

Pairs share the leader's route progress, pace, activity cycle and visibility rank.
Friends walk 0.9 m apart. Recognized male/female adults (Art Deco men/ladies and
Founders/Victorian gentlemen/ladies) use a 0.65 m arm link. Unknown character IDs can
be friends without guessing gender. `StreetSocialPose` layers alternating head turns
and conversational arm gestures onto the existing humanoid walk. Linked arms use
an analytic two-bone solve with the rig's own limb lengths; the legs remain animated.

The follower checks ground, water, obstacle, walking-surface and height clearance
before moving. A blocker, fright, capture, route divergence, removal or visibility
mismatch releases both characters. The follower retains current circuit progress.
The pair is reconstructed only when ambient traffic is generated; no recurring
crowd-wide partner search or permanent relationship schema is introduced.
Zoning pause and existing close-zoom visibility remain authoritative.

Editor rig check: write an absolute output directory into `Library/StreetPairs.request`
after compilation finishes. `StreetPairChecks` checks all eight installed Art Deco
humanoids on both sides across 30 walk samples, including hand reach, untouched leg
animation, pose restoration and unsupported-rig rejection. This does not replace
in-street visual review of clothing intersections or crowded corners.

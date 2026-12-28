"""Extract compact bind-pose data from Google's licensed, locally installed GNM.
Run with the dedicated art-tools venv; intermediates are not committed."""
import sys
from pathlib import Path
import numpy as np
from gnm.shape import gnm_numpy as g
out=Path(sys.argv[1])
b=g.GNM.from_remote(version=g.GNMMajorVersion.V4,variant=g.GNMVariant.BODY)
vertices=b().astype(np.float32)
groups={name:i for i,name in enumerate(b.vertex_group_names)}
np.savez_compressed(out, vertices=vertices, triangles=b.triangles, skin=b.vertex_groups[groups["skin_exterior"]], eyes=b.vertex_groups[groups["eyes"]], pupil=b.vertex_groups[groups["pupils"]], weights=b.skinning_weights, joints=b.template_joint_positions, parents=b.joint_parent_indices, names=np.array(b.joint_names))
print(f"Exported GNM body geometry {vertices.shape}, {b.triangles.shape} to {out}")

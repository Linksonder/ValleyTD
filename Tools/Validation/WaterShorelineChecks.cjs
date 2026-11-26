// Read-only geometry checks against the saved maps. Run: node Tools/Validation/WaterShorelineChecks.cjs
const fs = require('fs');
const assert = require('assert/strict');
const tileGuid = '497328d4f1e0bb747800dc225e8c010e';
const riverGuid = 'd56063e521244731ac81ad907e1144ee';
const scenes = [
  'Assets/ValleyTD/Multiplayer/V2/Scenes/TowerDefenseMapV2.unity',
  'Assets/ValleyTD/Multiplayer/V2/Scenes/TowerDefenseV2.unity'
];
for (const path of scenes) {
  const blocks = fs.readFileSync(path, 'utf8').split(/(?=--- !u!)/);
  const rivers = new Set(), tiles = [], transforms = new Map();
  for (const block of blocks) {
    const go = block.match(/m_GameObject: \{fileID: (\d+)\}/)?.[1];
    if (!go) continue;
    if (block.includes('guid: ' + riverGuid)) rivers.add(go);
    if (block.includes('guid: ' + tileGuid)) tiles.push(go);
    if (block.startsWith('--- !u!4 ')) {
      const p = block.match(/m_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}/);
      const parent = block.match(/m_Father: \{fileID: (\d+)\}/)?.[1];
      if (p) transforms.set(go, {p: [+p[1], +p[3]], parent});
    }
  }
  const groups = new Map();
  for (const go of tiles) {
    const t = transforms.get(go); if (!t) continue;
    if (!groups.has(t.parent)) groups.set(t.parent, []);
    groups.get(t.parent).push({p: t.p, river: rivers.has(go)});
  }
  let shores = 0, shared = 0, open = 0;
  for (const group of groups.values()) {
    // Check the center-neighbour method against independent shared-corner topology.
    for (const angle of [0, Math.PI / 3, -Math.PI / 3]) {
      const rotate = ([x, z]) => [Math.cos(angle)*x-Math.sin(angle)*z+31, Math.sin(angle)*x+Math.cos(angle)*z-17];
      const corner = (t, side) => rotate([t.p[0]+Math.cos(side*Math.PI/3),t.p[1]+Math.sin(side*Math.PI/3)]);
      const distance2 = (a,b) => (a[0]-b[0])**2+(a[1]-b[1])**2;
      for (const tile of group.filter(t => t.river)) for (let side=0;side<6;side++) {
        const a=corner(tile,side), b=corner(tile,side+1), center=rotate(tile.p);
        const expected=[a[0]+b[0]-center[0],a[1]+b[1]-center[1]];
        const neighbour=group.find(t => distance2(rotate(t.p),expected)<.001);
        const sharedCorners=group.filter(t => t!==tile).filter(t => {
          const corners=Array.from({length:6},(_,i)=>corner(t,i));
          return corners.some(c=>distance2(c,a)<.00001)&&corners.some(c=>distance2(c,b)<.00001);
        });
        assert.equal(sharedCorners.length, neighbour?1:0, 'Neighbour lookup disagrees with mesh edge topology');
        if(neighbour) assert.equal(sharedCorners[0],neighbour);
        if(angle===0) { if(!neighbour) open++; else if(neighbour.river) shared++; else shores++; }
      }
    }
  }
  assert(shores>0 && shared>0 && open>0, 'Expected land shores, shared water edges and open outlets');
  console.log(`${path}: PASS land edges=${shores}, excluded water edges=${shared}, excluded open edges=${open}; rotations 0/+60/-60 degrees`);
}
const shader=fs.readFileSync('Assets/ValleyTD/Shared/Shaders/FlowingRiver.shader','utf8');
const vertex=shader.split('Varyings Vert(')[1].split('half4 Frag(')[0];
assert(!vertex.includes('_Time'), 'Vertex animation is forbidden');
assert.equal((shader.match(/SAMPLE_TEXTURE2D\(/g)||[]).length,3);
console.log('PASS static vertex path and three texture samples');

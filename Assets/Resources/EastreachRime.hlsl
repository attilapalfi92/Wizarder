// The divide above the meadow retains snow on its high western face.
// Rise above the local base is more useful than absolute elevation here.
// A warm road reaches 50 m just below a 100 m summit on this shoulder.
float GlacierSaddle(float3 p)
{
    // Continue along Glassmere. Only the high spur above its eastern
    // headwater reaches as far as the switchback above Glasswind Rift.
    float spur=smoothstep(776,861,-p.z)*(1-smoothstep(922,1009,-p.z));
    float flank=smoothstep(321,354,p.x)*(1-smoothstep(441+68*spur,524+57*spur,p.x));
    float span=smoothstep(354,416,-p.z)*(1-smoothstep(1344,1461,-p.z));
    float datum=37+26*smoothstep(388,702,-p.z)+11*smoothstep(695,874,-p.z);
    datum+=34*smoothstep(861,1116,-p.z);
    return flank*span*smoothstep(datum,datum+26,p.y);
}

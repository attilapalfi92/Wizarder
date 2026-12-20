internal sealed partial class ReviewObjects
{
    static partial void SouthAnnex(Annex a)
    {
        a.Sample("Orchard husk",-38,120,"Orchard husk",1.16f,35);
        a.Sample("Summit cairn",-31.5f,120,"Summit cairn",1.39f,5);
        a.Sample("Storm granite",-26,120,"Storm granite",1.31f,12);
        a.Sample("Glassmere boulder",-20,120,"Glassmere boulder",1.52f,22);
        a.Sample("Glacier serac",-13.5f,120,"Glacier serac",1.34f,24);
        a.Sample("Ivory flute",-6.85f,120,"Ivory flute",1.44f,10);
        void Study(int i,float x,float z,float s)
            =>a.Group(FarSouth.SiteNames[i],x,z,FarSouth.Landmarks[i],FarSouth.Facing(i),s,FarSouth.SiteParts(i));
        Study(0,-36,144,.363f);
        Study(1,-23,144,.31f);
        Study(2,-10,144,.362f);
        Study(3,12,144,.316f);
        Study(4,32,144,.279f);
        Study(5,-29,156,.25f);
        Study(6,-12,156,.32f);
        Study(7,12,156,.43f);
        Study(8,31,156,.228f);
    }
}

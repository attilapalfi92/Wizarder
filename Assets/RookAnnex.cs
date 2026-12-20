using UnityEngine;
using static Rookery;

// Keep the post house models close to their working mechanism. Visitors
// can break the gallery supports and the gate without touching a journey.
internal sealed partial class ReviewObjects
{
    static void RookAnnex(Annex a)
    {
        a.Group(Rookery.Title,-31,337,new(41,-31),-90,.53f,7,
            Drum,LoftName,SpireName,Portal,Roundel,Bird,Lantern,Arm);
        a.Group("Aviary walk",-16,337,new(57,-38),0,.475f,11.36f,
            Flight,Foot,SideRail,Mews,Scale);
        a.Group(Ramp,7.9f,337,new(87,-38),0,.76f,7.57f,
            Ramp,SideRail,Foot);
        a.Group("Postmaster’s court",-30,351,new(101,-30),178,.484f,14,
            Abutment,Arch,Window,Wing,Sundial,Step);
        a.Group("Dead letters",-12,351,new(75,-21),-90,.92f,3.8f,Shutter,Seal);
        a.Group(Slip,7.9f,351,new(63.21f,-18.606f),0,1.514f,1,Slip,Mail);
        a.Group(Rib,25,351,new(69,-21.3f),167,.72f,6.187f,
            Wall,Column,Rib,Lantern);
        CopyCouriers(a.Group(Cote,-13,365,new(69,-21.3f),149,.97f,5.6f,Cote,RoofDoor,Rib,Lantern,Messenger));
        a.Group(Catwalk,6,365,new(77.5f,-33.71f),174,.684f,5.99f,
            Latch,Catwalk,Flight,SideRail,Rib);
        a.Group(Pavement,23,365,new(63,-28.73f),173,1.128f,1,Pavement);
        a.Group("Firwood wicket",-30,365,new(128,-30),90,.728f,16,
            Tread,Curb,Beacon,Spindle,Die);
    }
}

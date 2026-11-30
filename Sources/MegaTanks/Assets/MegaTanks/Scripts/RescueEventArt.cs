using UnityEngine;
namespace MegaTanks
{
    public sealed class RescueEventArt : ScriptableObject
    {
        public Sprite cage,crewPortrait,meleePortrait;
        public static Sprite Cage=>Resources.Load<RescueEventArt>("RescueEventArt")?.cage;
        public static Sprite CrewPortrait=>Resources.Load<RescueEventArt>("RescueEventArt")?.crewPortrait;
        public static Sprite Portrait(CrewDefinition member)
        {var art=Resources.Load<RescueEventArt>("RescueEventArt");return member!=null&&member.role==CrewRole.Commando?art?.meleePortrait:art?.crewPortrait;}
    }
}

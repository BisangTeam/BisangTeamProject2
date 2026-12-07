using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hyunwoo.ClaudeGame.EditorTools
{
    // 공포 연출 씬에 화면 밖 연출(ScreenBreak)을 단다. 그림이 없으면 먼저 굽는다.
    public static class HorrorScreenSetup
    {
        private const string Sounds = "Assets/Hyunwoo/ClaudeGame/Sounds/";

        public static string Build(Transform root)
        {
            if (!IntroBuilder.ScreenBreakArtExists) IntroBuilder.BakeScreenBreakArt();
            Texture2D[] face = Enumerable.Range(0, 9).Select(i => IntroBuilder.T(IntroBuilder.ScareFacePrefix + i.ToString("00"))).ToArray();
            Texture2D[] hands = IntroBuilder.ScareHandPoses.Select(p => IntroBuilder.T(IntroBuilder.ScareHand(p))).ToArray();
            Texture2D torso = IntroBuilder.T(IntroBuilder.ScareTorso);
            Texture2D blood = IntroBuilder.T(IntroBuilder.ScareBlood);
            Texture2D vignette = IntroBuilder.T(IntroBuilder.ScareVignette);
            AudioClip[] clips =
            {
                Clip("괴물/pantoman-monster-jump-scare-487829-loud.wav"),
                Clip("괴물/dragon-studio-deep-sea-monster-roar-329857.mp3"),
                Clip("괴물/freesound_community-monster-appearing-sound-41450.mp3"),
                Clip("Prepared/heartbeat.wav"),
                Clip("괴물/pantoman-demon-breathing-619441.mp3"),
                Clip("괴물/dragon-studio-monster-growl-376892.mp3")
            };

            var go = new GameObject("Screen Break (화면 밖 공포 연출)");
            go.transform.SetParent(root, false);
            go.AddComponent<ScreenBreak>().Configure(face, hands, torso, blood, vignette,
                clips[0], clips[1], clips[2], clips[3], clips[4], clips[5]);
            return $"화면 밖 연출: 얼굴 {face.Count(f => f != null)}/9장, 손 {hands.Count(h => h != null)}/5장, " +
                   $"몸통 {(torso != null ? "있음" : "없음")}, 피 {(blood != null && blood.isReadable ? "있음" : "없음")}, " +
                   $"소리 {clips.Count(c => c != null)}/6개";
        }

        private static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + path);
    }
}

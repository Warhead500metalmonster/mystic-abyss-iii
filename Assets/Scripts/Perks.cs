using System.Collections.Generic;
using UnityEngine;

// Yetenek ağacı: her seviye bir puan verir; kristaller beceri düzeyi ve önceki kristali ister. Durum Game.flags içinde saklanır.
public static class Perks
{
    public class P { public string id, skill, name, desc, need = ""; public int lvl; public Vector2 at; }
    public static readonly List<P> ALL = new();
    static readonly Dictionary<string, P> map = new();

    static void A(string id, string skill, string name, int lvl, float x, float y, string need, string desc) { var p = new P { id = id, skill = skill, name = name, desc = desc, lvl = lvl, need = need, at = new Vector2(x, y) }; ALL.Add(p); map[id] = p; }

    static Perks()
    {
        A("melee1", "melee", "Sert Kol", 0, 0, -1, "", "Yakın dövüş silahları %20 fazla hasar verir.");
        A("melee2", "melee", "Savaşçının Kolu", 30, -0.5f, -0.25f, "melee1", "Yakın dövüş silahları %20 daha fazla hasar verir.");
        A("melee3", "melee", "Ölçülü Güç", 25, 0.55f, -0.35f, "melee1", "Güçlü saldırılar %30 az dayanıklılık harcar.");
        A("melee4", "melee", "Damar Bulan", 45, -0.2f, 0.4f, "melee2", "Vuruşların %15 olasılıkla bir buçuk kat hasar verir.");
        A("melee5", "melee", "Deviren", 60, 0.35f, 0.95f, "melee4", "Güçlü saldırılar düşmanı daha uzun sersemletir ve savurur.");
        A("block1", "block", "Kalkan Duvarı", 0, 0, -1, "", "Savunma %20 daha etkilidir.");
        A("block2", "block", "Sağlam Duruş", 25, -0.5f, -0.2f, "block1", "Darbe karşılamak yarı dayanıklılık harcar.");
        A("block3", "block", "Kalkan Darbesi", 35, 0.5f, 0.1f, "block1", "Savunurken saldırı tuşu düşmanı iter ve sersemletir; darbe iki kat güçlüdür.");
        A("block4", "block", "Geri Tepme", 55, 0, 0.8f, "block2", "Karşıladığın darbenin %25'i saldırana döner.");
        A("archery1", "archery", "Keskin Nişan", 0, 0, -1, "", "Yaylar %20 fazla hasar verir.");
        A("archery2", "archery", "Kartal Göz", 25, -0.45f, -0.3f, "archery1", "Yayı gererken sağ tuş daha çok yakınlaştırır ve zamanı yavaşlatır.");
        A("archery3", "archery", "Avcı Disiplini", 40, 0.5f, 0, "archery1", "Attığın okların yarısı geri gelir.");
        A("archery4", "archery", "Hızlı Kiriş", 50, -0.15f, 0.75f, "archery2", "Yay %30 hızlı gerilir.");
        A("destruction1", "destruction", "Alevle Barış", 0, 0, -1, "", "Yıkım büyüleri %25 az mana harcar.");
        A("destruction2", "destruction", "Kızıl Öğreti", 30, -0.5f, -0.1f, "destruction1", "Yıkım büyüleri %25 fazla hasar verir.");
        A("destruction3", "destruction", "Çarpan Güç", 50, 0.35f, 0.7f, "destruction2", "Yıkım büyüleri düşmanı sersemletir.");
        A("restoration1", "restoration", "Ilık Eller", 0, 0, -1, "", "Şifa büyüleri %25 az mana harcar.");
        A("restoration2", "restoration", "Derin Nefes", 25, 0.5f, -0.2f, "restoration1", "Mana %40 hızlı yenilenir.");
        A("restoration3", "restoration", "Yenilenme", 40, -0.3f, 0.6f, "restoration1", "Şifa büyüleri %50 fazla iyileştirir.");
        A("sneak1", "sneak", "Gölge Adımı", 0, 0, -1, "", "Gizlenirken fark edilmen %30 zorlaşır.");
        A("sneak2", "sneak", "Sırttan Vuran", 25, -0.5f, -0.25f, "sneak1", "Tek elle gizli saldırılar dört kat, hançer altı kat hasar verir.");
        A("sneak3", "sneak", "Sessiz Ok", 35, 0.5f, -0.05f, "sneak1", "Gizli atışlar üç kat hasar verir.");
        A("sneak4", "sneak", "Tüy Gibi", 55, 0, 0.75f, "sneak2", "Koşarken neredeyse ses çıkarmazsın.");
        A("athletics1", "athletics", "Güçlü Sırt", 0, 0, -1, "", "40 birim fazla yük taşırsın.");
        A("athletics2", "athletics", "Uzun Yol", 25, -0.45f, -0.1f, "athletics1", "Koşmak %35 az dayanıklılık harcar.");
        A("athletics3", "athletics", "Taş Gibi", 40, 0.4f, 0.55f, "athletics1", "En çok canın 30 artar.");
        A("speech1", "speech", "Pazarlıkçı", 0, 0, -1, "", "Alırken %12 ucuz, satarken %12 pahalı.");
        A("speech2", "speech", "Tatlı Dil", 25, 0.45f, -0.1f, "speech1", "Hitabet seçeneklerinde 15 puan üstün sayılırsın.");
        A("speech3", "speech", "Yatırımcı", 45, -0.2f, 0.65f, "speech2", "Tüccarlar değerli mallarını da gösterir.");
    }

    public static bool Has(string id) => Game.Flag("perk_" + id);
    public static int Points { get => Game.flags.TryGetValue("perk_points", out var v) && v is int i ? i : 0; set => Game.flags["perk_points"] = value; }
    public static bool Can(P p) => !Has(p.id) && Points > 0 && Game.Skill(p.skill) >= p.lvl && (p.need == "" || Has(p.need));
    public static string Why(P p) => Has(p.id) ? "Öğrenildi" : p.need != "" && !Has(p.need) ? $"Önce: {map[p.need].name}" : Game.Skill(p.skill) < p.lvl ? $"{Data.SKILL_NAMES[p.skill]} {p.lvl} gerekir" : Points <= 0 ? "Yetenek puanın yok" : "Öğrenilebilir";
    public static bool Learn(P p)
    {
        if (!Can(p)) return false;
        Points--; Game.SetFlag("perk_" + p.id); Game.Recalc(); Sfx.Play("level", 1.2f, 0.7f); return true;
    }
}

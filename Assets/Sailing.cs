using UnityEngine;

public partial class Passage {
    bool hideHelm;
    void SailingPanel(){
        if(s.physics!=5||s.loads==null||s.wear==null||s.broken==null){
            Box(316,226,648,60,"702D21F5");
            Label(333,243,"Для новой физики перезапусти сервер из патча 0.5.0",19);
            return;
        }
        if(s.capsized){
            Box(325,510,630,123,"102B3EF8");
            Label(350,522,"Яхта легла на борт",25,"FFBC87");
            Label(350,565,"T   Вернуть яхту на киль. Паруса останутся спущены.",17);
            Label(350,596,"Перед подъёмом проверь шкоты. На гроте взяты два рифа.",15);
            return;
        }
        if(chart||paused)return;
        float heel=Mathf.Abs(s.heel);
        string bank=heel<1?"—":s.heel>0?"ЛБ":"ПБ";
        string accent=heel>=38?"FF9779":heel>=26?"FFCC86":"A9E7DD";
        Box(934,198,322,104,"102B3EEA");
        Label(950,205,$"Крен   {heel:0}° {bank}     Грот   {(s.reef==0?100:s.reef==1?69:43)}%",16,accent);
        Label(950,235,$"По грунту   {s.cog:000}°   {s.sog*1.944f:0.0} уз",15);
        Label(950,263,$"Вымпельный ветер   {s.aws:0.0} м/с",15);
        if(heel>=30){
            Box(413,116,454,43,"6A2B23F0");
            Label(428,124,heel>=42?"Критический крен! Сбрось шкот клавишей R":"Сильный крен. Потрави шкоты или возьми риф",16,"FFE8D3");
            if(s.risk>0)Box(413,154,454*Mathf.Clamp01(s.risk/2),5,"FF9C6A");
        }else if(Mathf.Abs(s.wind)<31&&s.lines[6]>=.99f&&s.anchor==0){
            Box(413,116,454,43,"102B3EEA");
            Label(428,125,"Ветер в нос. Отверни до угла 45–60° к ветру",16,"FFD8A4");
        }
        int row=0;
        for(int n=0;n<3;n++){
            if(!s.broken[n]&&s.loads[n]<.9f&&s.wear[n]<.05f&&selected!=n+3)continue;
            float y=310+row++*38;
            Box(934,y,322,36,"102B3EEA");
            string state=s.broken[n]?"ОБРЫВ":$"{s.loads[n]*100:0}%";
            Label(950,y+5,$"{n+4}  {names[n+3]}   ·   {state}",15,s.broken[n]||s.loads[n]>=1?"FF9979":"F4DFBA");
            if(s.wear[n]>0)Box(934,y+33,322*Mathf.Clamp01(s.wear[n]),3,"F77C60");
        }
        if(selected>=3&&selected<=5&&s.broken[selected-3]){
            Box(350,390,580,42,"752E24F5");
            int sail=selected==3?1:2;
            Label(369,398,s.lines[sail]<.05f?"K   Заменить оборванный шкот":$"Спусти парус на посту {sail+1}, затем вернись сюда для ремонта",16);
        }
        if(Input.GetKey(KeyCode.LeftShift)){
            float drift=Mathf.Atan2(s.east,s.north)*Mathf.Rad2Deg;
            float current=Mathf.Sqrt(s.east*s.east+s.north*s.north);
            Box(24,205,328,92,"102B3EF3");
            Label(40,214,$"Течение   {Mathf.Repeat(drift,360):000}°   {current*1.944f:0.00} уз",16);
            Label(40,243,$"Снос ветром   {Mathf.Abs(s.leeway)*1.944f:0.00} уз",16);
            Label(40,269,"Tab   Скрыть приборы",14);
        }
    }
}

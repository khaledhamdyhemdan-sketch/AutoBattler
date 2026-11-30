#!/usr/bin/env bash
# Emulator smoke check: install APK, launch, capture screenshots + logcat.
# run-tag: 46371161122-a
set -u
OUT=emu-out; mkdir -p $OUT
APK=apk/Chronicles_Android.apk
BT=$(ls -d $ANDROID_HOME/build-tools/* | sort -V | tail -1)
$BT/aapt dump badging $APK 2>&1 | grep -E "package:|native-code|launchable|sdkVersion" > $OUT/badging.txt
$BT/apksigner verify --print-certs $APK > $OUT/signer.txt 2>&1
PKG=$(sed -n "s/.*package: name='\([^']*\)'.*/\1/p" $OUT/badging.txt | head -1)
echo "pkg=$PKG" > $OUT/summary.txt
adb shell getprop ro.product.cpu.abilist >> $OUT/summary.txt
adb shell wm size >> $OUT/summary.txt
adb install -r $APK > $OUT/install.txt 2>&1; cat $OUT/install.txt >> $OUT/summary.txt
adb logcat -c
adb shell settings put secure immersive_mode_confirmations confirmed
adb shell wm size 540x960 >/dev/null 2>&1; adb shell wm density 240 >/dev/null 2>&1
adb shell monkey -p "$PKG" -c android.intent.category.LAUNCHER 1 >> $OUT/summary.txt 2>&1
sleep 25
for try in 1 2 3 4 5; do
  if adb shell pidof "$PKG" >/dev/null 2>&1; then break; fi
  echo "relaunch $try (translation SIGILL flake)" >> $OUT/summary.txt
  adb shell monkey -p "$PKG" -c android.intent.category.LAUNCHER 1 >/dev/null 2>&1
  sleep 25
done
shot(){ adb exec-out screencap -p > $OUT/$1.png; adb shell pidof "$PKG" >/dev/null 2>&1 || echo "process gone at $1" >> $OUT/summary.txt; }
tapw(){ adb shell input tap $1 $2; sleep 4; }
shot a_home_guide
tapw 222 247; tapw 222 247; tapw 222 247; tapw 222 247; tapw 222 247
shot b_home_after_skip
go(){ tapw 84 84; tapw $1 843; sleep 3; shot $2; }
for x in 50 138 314 400; do go $x t_tab_$x; done
go 138 u_heroes; tapw 143 290; tapw 197 339; shot u_heroes_water; tapw 95 460; sleep 3; shot u_hero_detail; tapw 447 378; shot u_hero_detail2; tapw 147 813; sleep 2; shot u_equipment; tapw 270 892; tapw 95 460; tapw 392 813; sleep 2; shot u_skilltrain; tapw 107 855; sleep 2; shot u_runes; tapw 270 864; sleep 1; tapw 270 892; tapw 95 460; tapw 147 866; sleep 2; shot u_ascend; tapw 270 916
go 308 u_summon; go 393 u_events
go 477 f_more
for it in "146 458 s_daily" "146 539 s_achieve" "146 858 s_shop" "381 858 s_mail" "381 618 s_relic" "146 699 s_towers" "381 539 s_afk" "146 618 s_login" "381 699 s_boss" "146 778 s_laby" "381 778 s_arena"; do set -- $it; tapw $1 $2; sleep 2; shot $3; go 477 f_more_back; done
SW(){ go 477 f_more_x; adb shell input swipe 516 400 516 950 2500; sleep 3; adb shell input swipe 516 700 516 950 2000; sleep 3; }
SW; shot f_more_scrolled
for it in "146 524 s_bounty" "146 604 s_gates" "381 604 s_eventadv" "146 684 s_season" "146 764 s_guild" "381 764 s_friends" "146 844 s_tourn" "381 844 s_settings"; do set -- $it; SW; tapw $1 $2; sleep 2; shot $3; done
go 477 f_more_back2
tapw 380 380; sleep 3; shot i_formation
tapw 270 480; sleep 2; shot i2_formation_tap
go 226 d_story
NODE=$(cat tools/emu/node.txt 2>/dev/null || echo '84 524'); tapw $NODE; sleep 3; shot j_story_node1
tapw 270 884; sleep 4; shot k_prepare_team
tapw 270 850; sleep 8; shot l_battle_8s
for i in 1 2 3 4 5 6 7 8 9 10; do sleep 1; shot burst_$i; done; shot m_battle_20s
sleep 15; shot n_battle_35s
sleep 25; shot o_battle_60s
sleep 30; shot p_battle_90s
sleep 40; shot q_battle_130s
adb logcat -d > $OUT/logcat.txt 2>&1
grep -iE "FATAL|Unity|libil2cpp|Vulkan|GLES|native-bridge|ndk_translation|houdini" $OUT/logcat.txt | head -80 > $OUT/logcat_key.txt
exit 0

namespace StickLab;
public sealed class GenericHidMapping {
 public int X {get;set;}=48; public int Y {get;set;}=49; public int RX {get;set;}=51; public int RY {get;set;}=52;
 public bool InvertX {get;set;} public bool InvertY {get;set;} public bool InvertRX {get;set;} public bool InvertRY {get;set;}
 public int A {get;set;}=1; public int B {get;set;}=2; public int XButton {get;set;}=3; public int YButton {get;set;}=4;
 public int LB {get;set;}=5; public int RB {get;set;}=6; public int Back {get;set;}=9; public int Start {get;set;}=10; public int L3 {get;set;}=11; public int R3 {get;set;}=12;
 public int LT {get;set;} public int RT {get;set;} public bool InvertLT {get;set;} public bool InvertRT {get;set;}
 public int LTButton {get;set;}=7; public int RTButton {get;set;}=8; public int Hat {get;set;}=57;
}
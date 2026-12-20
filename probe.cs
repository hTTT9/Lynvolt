using System;using Lynvolt;
class Test{static void Main(){var paths=Radio.Paths();for(int i=0;i<3;i++){bool c;var p=Radio.Sample(paths[i],i,out c);Console.WriteLine("{0} present={1} level={2} charging={3}",i,paths[i]!=null,p,c);}}}

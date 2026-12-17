using OxyPlot;
using System;
using System.Collections;
using System.Collections.Generic;

namespace MolekuGUIDLL.Controls
{
    public class UnmanagedDataSource : IEnumerable<DataPoint>
    {
        private IntPtr dataBuffer;
        private int samples;
        private int axe = -1;
        private double zerolevel = 22128;
        private float SX, SY, SZ;

        public UnmanagedDataSource(IntPtr dataBuffer, int samples, int axe, float sx, float sy, float sz)
        {
            this.dataBuffer = dataBuffer;
            this.samples = samples;
            this.axe = axe;
            this.SX = sx;
            this.SY = sy;
            this.SZ = sz;

        }

        public IEnumerator<DataPoint> GetEnumerator()
        {
            double t1=0,t2=0,t3 = 0;
            for (int i = 0; i < samples; i++)
            {
                //double t = i;// compute the x-value based on 'i' or use your own logic
                double val = 0;
                switch (axe) {
                    case 0:
                        val = ReadValueFromUnmanagedMemory(i * 3);
                        if (val != 0)
                        {
                            t1++;
                            yield return new DataPoint(t1, (val - zerolevel) * 9.81f / SX);
                            //yield return new DataPoint(t1, val - zerolevel);
                        }
                        break;
                    case 1:
                        val = ReadValueFromUnmanagedMemory(i * 3 + 1);
                        if (val != 0)
                        {
                            t2++;
                            yield return new DataPoint(t2, (val - zerolevel) * 9.81f / SY);
                            //yield return new DataPoint(t2, val - zerolevel);
                        }
                        break;
                    case 2:
                        val = ReadValueFromUnmanagedMemory(i * 3 + 2);
                        if (val != 0)
                        {
                            t3++;
                            yield return new DataPoint(t3, (val - zerolevel) * 9.81f / SZ);
                            //yield return new DataPoint(t3, val - zerolevel);
                        }
                        break;
                }

            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        private double ReadValueFromUnmanagedMemory(int index)
        {
            unsafe
            {
                short* ptr = (short*)dataBuffer.ToPointer();
                return ptr[index];
            }
        }
    }


}

using System;
using UnityEngine;

namespace KazGame.UI
{
    /// <summary>本人作ホットバー枠（112x112透過PNG、大枠金=装備中・小枠上左=予備・小枠右=ポーション）を埋め込んだもの。</summary>
    public static class HotbarFrameData
    {
        private const string PngBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAHAAAABwCAYAAADG4PRLAAAcj0lEQVR4Ae2dW49k11XHV1Wdqr7NzR7HwbcYm5DIcaJgCxElRiR5" +
            "CCAhbhK8BgGRkAJCiEgICSHxDXjmQyCB4BHxAAoiUggkTgi+22N7ZjyZme6e7q77hf9vrbOrzrRrerpOVXdXj3t317ns+17/vdbe" +
            "e+3LqfzK137Hyphuv2fn1jdsOBrYqFK1fl/30cgq+hvpL/+34RD7odz7trq6qqQqnhx+bVTNkx6GHYFkKlViwU13PXfaLXv77bds" +
            "MBhYVe/zmD/6wo7VqlXLajX9Iv1b2wMbKq1uv2K7Wzt24aFzdvnyiv34x7ft6sWX7kpu2cqdKHhXJs9eTg8FzgA8PVhNzekZgFPJ" +
            "cnoszwA8PVhNzekZgFPJcnoszwA8PVhNzekZgFPJcnoszwA8PVhNzWk21XY2yxh9zxamjO/5RvBlUjwFYeYFcLSxccmuvH/N+r2+" +
            "iissi2SWBgaNS1Waj8FgaK0WfjB4kvZFGpzwLt3NSBoc+Y84sNd7hbpRsV63rburaYqxY/eRN/MAONpr921z56bt3rljOzvborBU" +
            "aTmJXa0GnnqvCCjek4oNLMLvBA+gQrsGYPivCDwAXVs7Z43Giq2srFuzuROIzgHb333nvH3zi3tzxLBcQcsCOKo3NuyDm7es12nb" +
            "7vYt293ZzAnvEKiUOa2FICCOuUvWjpN8wGVuHKx4FNvJP6iPbCA96rDXsdrFRwXgmvUHfXF6e24Q85QeiFt24dJDpQry1nvvS8nc" +
            "tPbutjhw04aDrtWkHB6J+FV+ipVnwAAm5zkHD/GIq8Sr9R1cQLNc3DoXOgcqnBTlreYd+a3YxUuXxYmrespBl2158wBxYLfTK0WH" +
            "XrtjrZ0t29u5Jdr3rF6vuZbfWy9xj3ATkGLwSuO+8Q9HHdBWPMCMof2T1agmrlPb2dy2LKvb+UuPWK/XvW98HyUPWbDA7EUeithd" +
            "ic/hsG+NehbgwXn6+VQRCB4CPFKuVlYEmCpSRZM6QhCuJY6h/uqaPhrquS/gsAmAZ8/vgxoiS3W+TAEhpvjOwWOOLQgvAKo0rbWZ" +
            "oqxYXeEHoIe8dTCZ+oMT1RiOBaegnSneB91zVpYeFbr84gzvcEAlCM0FAMbkxm4WA+gCiGhoJ71BjEliJnZBk9jPzIQC2WgYs+ET" +
            "q8M9jfkgpyi09u6/k3geMhfD8qxf0epw2fvI+Co7jAiaJvqK66JnuShK5/HQsUnojWvMRwabQxU0K8d/Lugk5HJVKmLTRWdKc14g" +
            "QYs41a66diZeaa/p0JyZCQXEgSUJkoOWxnmTKHNQJxYln2Io4njB4fp577ZsfkvmYtmDlaY2QnPcgeFZ3Mh1MSbi4TpOwxvZxcT+" +
            "IMVSuhc6bfgxbq/mplBRKsB5ESEVpOgydzIPQAQaB5YzhGO2IMI7r5SL6MBQCAgG74r/qJI4MP3ld8ygSzkj8O5Cv3xM90o/VY+E" +
            "n/tbfDL3Sv5U2JdWpcES0NJBBMgjJKxHnfdyx23iqSDv0WcyK0uQmrr46D3LDkMOV7Rimxe9UnSlZ2ZCgcxVVJP3Qz85Q9C1V4ij" +
            "oymgBWuPOf3oEjt02ZfJY/leqBNSrZTo6wrnoyqVI0ciqabMh+AfvHhTEZUePR1VKUvHW74XKsJCW8ToURm0MJqfUDr0REMLo1ms" +
            "0uYbL94qHXZZA0qZXS5raEUqIMgkrGbOBxkTS4uv2b4UQwp3rybOiOUQ/MaL2+UKuuShslu3ytVKJnTVQGlCd+irzo6iG8q+Q5Zq" +
            "kMZgPGsyO8d//XOIzdJ6+6WGMGu2fcnezJlEqQwD8otejBYh6WHRXNjIVm1vkCfiNy6HN1//LODNDvrhUzhZn6VlHlwx9LaJ9oml" +
            "EFr/KUKx1/UoTOqNzhL3H764OYv3U+m39JIK71gINAhLP4Z2kEEFNaKjdTIrtfsvZpqFYr621Fn9cBz4x1/atZLCZZZsnbjfzEVg" +
            "iWwAnK+4dvEk6OgxCsRatSbwtBJbSwa1C71EzNODsDeeNGNKabqfZPtnX25pT356e7Dv5SmcN37BD3Tx6fDT2sTEEqtbOv2WrWRr" +
            "bl/2stdpRVAmd/XkvdIDIvuLr/W09PAADw+YU2lldq1Wt/Vzl7wX0+3sitskPkVk9jhwmgSmJnR7/bb11WNda8wOZAJvXadhNFY3" +
            "rNPa85Xg98Lgb35rVendy/XBtM9ae6x8nt3UatqvsHbBF+NylMig2xKEQkzL32OMqDhhGdpItYytTlPPajNJStwbolv+YWFZejvK" +
            "JTe0eTisrW2oojzk2p52axfXiafc71//5qpEt6zLtgd5PKfxVlaEVlp726PGcN1WVtetqjavq2X2UBYQHUCoAXgO4D6aO4DhDzWc" +
            "45aw9BdAD81LXXsiGHLu7ul8l33g/dWvw9XUgI+uKQsgFKvs7WyNKucvCcCarW6cc7BgFe9o5JgBhXt2YPzR3b0XSyS5v8Q87l+W" +
            "CcBOp2O9tjivcMLPt365rn0S82Q98vEgXOelQk7+4yPFn371o81x+yk9L4D74zuy9z/5Uic/mau07uHI8naSES8MwL/91hftxS80" +
            "7N2XX7drr12R/lLF8o6ICE77JnUY+kzXa2rM2NNADX3qUPse+n3u8jNEt6p+kHqxPZ3Fhj0doIH8e3wnSaklTXtuAP/819bs4iOX" +
            "U/FOs3w79uYgEW2ee/aXv7FeKvz5x56zUW3VNq+8msKPVh96yZ76/GP25Ke0gZKBd7aiSQBOKMzEYdKSSsUmVgwdqjgvuv1gLjW4" +
            "3EbMPPQ7PgPR6zadI6vS7HgHh46NdkDxjgaIMOxmGvXaNupr69lIo3c4nR4uwxpxeE+DwtFQfhWWUQZszB7Eai2zTPsZM7bFqTN0" +
            "89od+6d//BEZOXUgzs2BKjRm9ImnP241EWpjTRViNRixUpU+VABWKvUg7IgxokAUeOhOIRd74X1ljTZ5ujJnoDc5DXsMM6Qkd7BU" +
            "GQQcQFQq3OUmf2xhG0rMWlcgDVMaEQ4xjHj2XrHCKTL5QV/rsl3XkdXVe67UV+22bdmTj2b25lWf9rgLxMe3v/2hIye9xEtyWQSA" +
            "o5d++/fs4uotu/PK34u2Xeuqlo8EgKhmFWlsGGZg4I6BzhUd9CEiwIGg/mkmtbkTOx+CALJeOdkiTVvRFjqAKYzcPYX8wrCDsLSr" +
            "YDUirPDwZ0XGeJRIKzqjFMVDRzuTK7r31da++dp1+8ynPmGXLjTt3/5z/oMUlNCxmXkBHP3q73/T1u2K9bfftqzS1qGpffv3f33P" +
            "3n/3jq2vVq3ekKjKtHoRRGRQtfW6XQenpo2gMbwT4emsOMHRhTGzKIILCDovsaFF3AIHVgFFcAkoN/kN+8AWoBiLAiIXcKeWmPXF" +
            "4tjB/VV5eP75y/bUkxv2zCcftV5Lori7ay88/7C9cbWrUIQIs8xcOA+Ao+c++6z91BMr1nznNau2b1m3V7F33tyyV3500159446t" +
            "rtV1Ku7Qd/A6DWEiJ25wCm2Zt00QV4QdeK8TgjvV5XMCOmzKSnDiAUB6s2MjMCar65yvnfpgzDwllUH8qD9t1ZborchhfaVqjz3+" +
            "iD3yscwefvSiXX3ntq3UZX+uYZcfyeyN90Hfoxkns4wPZQEcfeV3v27rmY4ZufkdlVJis1Ox69e27Z//4VV774O+Xd/uWfdWmklI" +
            "7ReVGhBykQZHwSL6Bw5EIDaA5Eb3eBf36c/Ygs0dA3nlf2JoV3nLw7tuVG8CO3EgrnBzVRy4Xq/b9757XVqeln3hF59R2JoNaG8H" +
            "Pfvkc89Ytr7HkcvE6AkuKxdmW1slF/vsvWWt7ru2feMtu7Ch86W//5794Hs37IMbPXv3VteudpgTXBVhRECIJtqMiZ8j5CJRz84j" +
            "8uN/ieB4lw1eExW9HaQtdBfscwD9Fm8ADcW9YvDkaQWI2Ktf5O1t1pVk+Ikq3g82Ne3Vts+/8LR96nPP2Csvv2Gvv/q+vXu9Y51e" +
            "gctJdAlN1u6Uy+RAnZWquvq9rS1784rZ93+4ad/70ba9tzWyGwJvT913RGTAw0pMyAfRuestB9FZDzo7GBKtyV6+HIocHILFY4KI" +
            "N7fxG7E6//oBC3rZb3KvxMNiRXVl7NquzqHRsKUrafnks1V75rmG1Vdr1rou+91QNOyPZtnedXA7RS9jFE49zJF6dd/59mv2g//b" +
            "sTdUo69s65R5gFO8TAmldaPQjw5L0DHSdJ5hvJhzFblQS6c48RVcgx0Gv4RKwIcf2ctviEiH2/3e71Jl+KEkPmgO7OYepz8N7NqN" +
            "XWveOa/zblasWm8r//Scy9LmfjlYnLtO3y+XSY4SyTSVVNe4r6rnigbrIwbW6g3CeSytSMSGDpBXLsp5iMDgFwoS6SfyO3QFLkxF" +
            "Te7j99zPOI3kcMh7VePJoR9rQr7z6qHK6EoCj1spTsnHIaM/Nm8CMBF0tjRr0mZokOA1FS7zw+lS71Hv8BVgqElz8ORRL6QFYLhg" +
            "9oOX7MP1yK+qaORJmlfnSFLnfDZO7oCzXRAceSbmS0C7k0pGoBrsIlLBEcM1gedAIjpzLou4SUB+hWTAwzXEZHKn/p+EmYjhHDg0" +
            "RJKtrmRnzOgN9Enk7PBpZneNpw4fTrUzcRIiU5A5cIXaMH7kIf0SUB8WT6ktA/7jAzQqU8gF2thoZ/06zv8MRDkBr1nfVV6zp0x3" +
            "HPARNxCd9gKO8h+EYODtnBiUuB8oqb25n7/Zc3q/EFpNTgWkHWTaik6RgiA+U3W7Xwwn6S4OLJfNmMtjhiGGIQk8CgMIxCrBmt+j" +
            "iMcPTqQ77cpGgKh46lapwxkSBJ/UQnjytADoJPb8znQJJXNq11TYXBntvUyhGdxHbQ4OJHKexbPesUF1eZKG5IGJzhb9uGqGqi7K" +
            "43k+4fwdljalt1h7uzekI4OaLMROdEJVfNixYIqchwv+MBCq6Ba2x3WF02i7NeOlDGV5Ox71mZzJ/RSAWH6L9bjjIgqooAFZgOcA" +
            "hYWjcS+ghvKYwDwu2MbpJCmBIkEy1IdFGhrRIpAnz7N31MYhlvJBK7MRJLObCT4qrQ+YZEPJ/Z9YJz6IfSqI4X2fz9nzMmsIAEOh" +
            "HR2VqHTM0tdW0N1GbqNv4C+zRn+s/kuLUObshhxCLu29d2i8M4RA5A/wgCxEJPdpZrrtNJ+LtWPJxdgo3xzrDFRMPAPgwO0C4LG/" +
            "JX3QdFI5ZbZmRgWgZrS7rCDrs0pChQ9IoiswKXFq5xKgE5fjf/LKJZB8zlGwDZRnLRJw0AB2qLJ02l1fERfcePx5nCVFcWBJMSEA" +
            "aTBYtkC74QeWKypXQd0VJ6CWTGOWkhzS7yQ3qmaerUkFpgxknaUccOH+ztghkzhWb+VVaVoFxiozCutzbNABiujfRaYoFcLU5xe8" +
            "UMGJExIea0nzxDwPZEHGs6tn1HzoRKusS0XcCzxfdBXelvqqTkyhPZglq4M9SVHNuAs9Lz/Y6eemMIzAKrWBAWDylPs9xhtTX85i" +
            "qlopT+SOHLHYii3jGAdWIMZaHLda2ouGP3l1nDGLI3VeWH7gpYcIikdl9te7IZrw3Um3gTFjAmSABJeRN7iP1kBtOetIybwPMfAz" +
            "I1FOwHtpABnAs5LMC5lKqoJPbzecKhowa8PniRIl19tKZIyzobxznAk2Q1XIgSZ3o01QhaRGLrnRQL5cDiv+VRYtTBABvB2U+AE8" +
            "/e8zEEE/9Q56yNoTNDHmDYkA90W+xH15xUMxDxfCjfDp9Mp4ggWYknTpLdYg5X85YgfX1UlHZkoejs3KoculRYAzqVA8wXHdtvbY" +
            "a2jE8+kAcFKG2Qgp4AYixrjd00PUaq+7HhcA5/XdR5slmX22fM3g2+ueyuAz8IRTLaQ8viJc/Rnyf4A5uM4eEHBGpwMzUXoYQaxd" +
            "7Z5t7er7SVoqH+1haC8gzP7Cn/Tsw4RoiR7QP69gQg1tDGKeeUxX0GuvxtBnWCJk+/FfmkQhqJflw5dqA8ut7WXxT6/T17cDtbTQ" +
            "u+BegceFDM4bv57oA3N/YVzo6zGBGLbBdUgTuQtA9vwHkFNlxlJ9+HKOcWBbfVAmRaU/1AAYkzeHQZWluR4s6RKUQxTcmXZTyYIp" +
            "ptgVFa6tx15KpVm6D19m7K8rY/Zuv6ctYE2raSLUxSVtYB5RCKcysR5FGEAITiqK9XhOOVY11PcJa6wJdQBZz4piO9yLH8lctg9f" +
            "akFnKsSMxBN4HMhaq0MctSUJQBFgAuWMcR6R9yJw+5MIUdkX14kDJTpHUtCzNQ26JE1M8SOZy/bhS3Vipsr5/eX88Ds1VQVmXamL" +
            "zrwiQCzq/Kkwyjh6UE6YEn4uOut+fIk6ZRoLUindFNoGH2os0YcvM1+JXILarLzuQwBm5lndnRcS8PzTqyXiPK4gqYr5nXzT+/TB" +
            "+8AaK+xZZBPoRJLslyjAuiwfvvQWrAzhmNXup922UhKzF52PFp8mQ2VjMRac1t7ds+bmpsSnNDE0AowPU+uS7vK/bB++LDeGoCAS" +
            "OyjvATEtLUQUhUiWQ95x0MOJGzhtPxeRKcdFF4Dq8lFngcisBOAlLnV/sGNuxliCvgxhvR31hiO3DKcZr8WwPOtXtLpHbOxKKWWq" +
            "OuGBFOIggRw4arOTZVzMUnEvOtA08DyNPJuAQHNHM97XjLwrsdHb5u7F/Di5uOjnul+vqG5b9FbyOY9HaVOF3EzJQzHy0if2knk+" +
            "fEwV9DT0Ts2l8UfnT6/upEwq8zSyFjkLhJRjgScOk2d3ywfzRfwm/BeYqssTRfP2s5hK8blM6ck5GaE5ylPVq+eSWjbFZH3J/DKm" +
            "39U5oJp+8QNYFTlz2QGgajNbzMpEusAwUa3uhqsYPe6+GBnC6N8/JaRK53TzIZHcQdFNgXg5aMF9xRgXVWLREtBIUg+kA12j6hTT" +
            "i+ds0C+XcGu3JR2odrpW616DETuTnluhwB9O81hsgC6Rf3+CDh7LCskw1JLJBB6qtD7EgmhyclEqt6Is8Xhx91C8iVv0t5gSk5cQ" +
            "ngEcr+THE5t6ya5d9UNUpzoeZPnj775u59c4galnHS1sEpYyKooKl1V1QtMJmmJ5vUOSgzTOkho71rxwTLR3wESjdqdr7ZYOGxIg" +
            "XQmlrR2OQokQOrxibAB/vxm3V/sdZn4vxg3nRQQHVRDtkZ85FQ/QlBK7MVrxWtvVLHYffSj/tdmPVi6Xg8OH2g8ih/3QSwZEaMSP" +
            "zhinPu1sd+3W7bYJzzEBi2R1/1QAT56qUqwubrmAC/mjQxg0PSgJaWLKZYC1NNQQ/yE+kTnFki6gGIuIYn/5iqSPoQ6EiuEQe+Xh" +
            "Ok5J9KO68uHD3RSCe4s5u9u16FL2OeUx4efx3COZ+caBKom3fbpTy+l/Lruh10kDBwbecjkYOvJSR4pw/BaLlSlL+gXxitRDoOXc" +
            "GZEcWZE91ZzB9lfElGjpCV1qibchA9hdSaUyDjS7oVMMl8s4yQMUr2SFiiYncOgLuG4nVqb5xtVCAYrEW7YPX0oX6lWwkN1ZHqMK" +
            "RgGjZgapZoljMX4jdcA4oDzMsLsz4l/PeWYJy8xDT4f/+OGzvn5U+cKdG3NMuXGGoPnQ+wEpJe8l7wwlIk1lKxK6R2JZCJPZ09mv" +
            "PvLpJG8zlLgKPNbkzx71oULQfT8MCUNkqvQTDPL4AVExJCe1433lnyYhgTSOv0A8J6ig84H+h+I8VNYP58kTUgKk7ekXMlGIIUtz" +
            "XgW7Qz1O+I0EFHkeP3Wzr9OPqpwVOqMhzgM5SPElTouooeDdBZvEQUz6g9Pw44Py5Bf7cMMm4YD/GM96/2/skkLJIg/HjEsKhe1i" +
            "zSwfvswY85QxnOVHwZAuKxr2rTZGtiLVWp2ujIg1EIg1Tuy9hxkMu1LF1YlBvyARBJwAcI+Ad1lHuCKMxOHReQ3mVN9J7B5UgLIQ" +
            "hO1U6D4zHfajKRnfoQvIaF+i8pMvfgpfaDIBfpk+fJl11HCXMT7hqbairi93/vwLH7fzF3at+183XXzebA1tR4To6Cy1lcaHj3T2" +
            "45GVqB/BDPVlXKPBMoYcROwcjNyt+M5zgiV8hc/EVc5SoBNIhG9/llWuMaLpv6T6dV7+Lq1X7eLFhj7vw2pzOciObOVZs+JHMl07" +
            "o1pBRyfmUpMvT2Yhl1k+fJlJ+V7KcDzJ3o4G8FrJvHauYs8+rW8bNfv28mtb1hN7dtUh8Bo9kKZABfaaC0ly0eO1GGLJOLnGS/gQ" +
            "o0E8woR7nCgBTGEjPnUKc4EjwhftnX+Ey99zwgqwQCIJX1TRpDi0J85X7dNPbNgvfPFJW1H6u/RCRQ/3qbTTZpfiRzJpcsiWZy1P" +
            "F3WAFmR4Xhd1OeyHL7Neyc0KaCpava5tb3dsZTuzp54+b5/99IY199oSUV3r6BTLTYjgtVlc7qVOhA8iQShIyaaTeApZ5TBBHKcS" +
            "d/2oBMIk2jRCorHPQXJ/Wp8jb4BDX8ppK1/5g4LrWf8uGMV+9UrPnn3ikv3c8+fsM58+by9/94q99sqWQGv4ZlXicl2p7kUD5wEs" +
            "lcWzpbTp0DEGXjSIpJt6o8U8FJ+zO3tR1KLlYZ7/9/VNa1T7WorAXGBHSxGq9uyzF+yrX37azunc0Oord+z9OxoYOzSCBKom7oOQ" +
            "KjQ/KEw76kd18ZCLL4gdbZJuTjB8JgUz/tyrbgJWRAylGDnXOwB6sXTJi+f46UKaK2p6f+axVfuVrzxuP/v8U/Yf//LfOrG3ac1m" +
            "1Zpd6UNVMVZp2PUNREzie38mLw4aFY90kA4x+3ISH74sq4mp/PCdndFltR0Przd0fHFmN242dTa22cMPnbPHPtawvWbDHm0JIHVs" +
            "gsgUFhDdSkcxa1WJA+ZWDmKm9jTToiIWFtG+yKuIFMv7mPYasCdfGhMI7AfzhOzM2zXF7SG0A0o9s3TgeYg8UITImsNUulpBaD/9" +
            "+EVr7u7aD//nHbv6blf5FVyKd7els0Il/juhySYLSo9rGDiCvHlHSPFRppP88GVZAClN5YNdTb6ojaEwzRtD297q6RDxgW1sVO2T" +
            "T13wGhrnkQanpSGLnzEj8DjqkloMl7DPAuLgHyB9oRRE94lhxCJjtFT7ORYEzo8whI+DC1BQM4wJAGn+BlKyR1ua756C6GrvkBxv" +
            "vrpp139yI5cOarf16YIdnXe+q2ZbEy0O3uajLwRy6epoJp5UvsSBGCqpVxA9H+eHL+cB0PN9bbOrg+ArdvmciC7xdFtt4k19e7ip" +
            "ZfeA65sqIbB88wsDoHBXcON4TOUgEgY3iViBCVECYwHogYhF4eXXgfEaICtPizCmnjFh6CkicnFSJeNBOWAjqgOujlarHaCuNhq2" +
            "vde129qZtNcWIAXVC2kXzbJ9+HJeAClbZas1Gq2o1a/q0NeuwOzoswJtafSprE5kHtxnIodDITeRWVa0IRNnuWEn7qJCwJW4hz89" +
            "C1TiZO2t92q4efzyI4hh2EZdwCsOpCD+4MQY9pBOpObHX2oY1FDEPXnYEXDbOrjdPXDNzf4PZC7Thy/J4iIAJJ7K27e7owuNodo2" +
            "ARl0cgIHdrIACAcG73r3f8DJjTwCBLgkOz6t4wDKwtffMNTwdk8WAp+4PQyiVaHgVzhQZ/YIQM2us2tK4ND6eUcoMuMp4M4fO1z5" +
            "0NYHzZ7GgY2UdMrV/vtSfPiymKlFAUiclZ+0+iPN0SPgwMcJNKaZbERz2eUGDxgHFkAmAAZHuaN7iZ5phAyIlYIDkAOYJ+L6WdpF" +
            "dSwAM5IIjgPGFK/XgUha8eCPA6MnWYtE73k9sQ9fTsvRIgEk/jE+0xJ7gOyWppwwy5k5xRQ4A/AUg0fWzwA8A/CUU+CUZ///ASUM" +
            "lfmFk7VtAAAAAElFTkSuQmCC";

        public static Texture2D Create()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(Convert.FromBase64String(PngBase64));
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }
    }
}

using UnityEngine;
using UnityEngine.Events;
 
public class HighlightGhost : MonoBehaviour
{
    // Variable untuk menentukan jarak maksimum mendeteksi hantu
    [SerializeField]
    private float _maxDistance = 10;
    // Variable untuk menentukan sudut pandang mendeteksi hantu
    [SerializeField]
    private float _dotTreshold = 0.8f;
    // Variable untuk menentukan apakah pendeteksi 
    // hantu otomatis aktif di awal
    [SerializeField]
    private bool _autoActive;
 
    // Event untuk memberitahu bahwa player melihat hantu 
    public UnityEvent OnSeeGhost;
 
    // Event untuk menyimpan status 
    // pendeteksi apakah aktif atau tidak 
    private bool _isActive;
 
    private void Awake()
    {
        // Jika auto aktif true
        // maka status pendeteksi aktif dari awal
        _isActive = _autoActive;
    }
 
    // Function untuk mengubah status pendeteksi 
    // menjadi aktif atau tidak aktif
    public void SetActive(bool value)
    {
        _isActive = value;
    }
 
    // Function untuk menentukan apakah 
    // player melihat hantu atau tidak 
    private bool CheckIsPlayerSeeGhost()
    {
        // Mendapatkan reference tranform main camera
        // Menyimpan reference di variable PlayerCamera
        Transform playerCamera = Camera.main.transform;
        // Menghitung arah dari first person camera ke ghost
        // Menyimpan hasilnya di variable ghostDirection
        Vector3 ghostDirection = (transform.position - playerCamera.position).normalized;
        // Menghitung apakah arah player dan ghost 
        // searah/tegak lurus/berbanding terbalik
        // dengan menggunakan perhitungan dot product
        // dot result = 1 -> searah
        // dot result = 0 -> tegak lurus
        // dot result = -1 -> berbanding terbalik
        float dotResult = Vector3.Dot(playerCamera.forward, ghostDirection);
        // Jika hasil perhitungan dot 
        // diatas _dotTreshold (mendekati sejajar)
        // maka ghost terlihat oleh player 
        if (dotResult > _dotTreshold)
        {
            // Mendapatkan jarak dari First Person
            // Camera player ke posisi ghost.
            float distance = Vector3.Distance(playerCamera.position, transform.position);
 
            // Mengecek apakah jarak masih 
            // dibawah jarak pendeteksi maksimum
            if (distance < _maxDistance)
            {
                // Jika ya maka player dianggap melihat ghost 
                // Function mengembalikan nilai true
                return true;
            }
        }
        // Jika tidak ada di dalam sudut 
        // pandang dot threshold, atau
        // Jaraknya diatas jarak maksimum pendeteksi
        // Maka player akan dianggap tidak melihat ghost
        // Function mengembalikan nilai false
        return false;
    }
 
    private void Update()
    {
        // Mengecek apakah pendeteksi gjost aktif
        if (_isActive)
        {
            // Jika ya maka mengecek apakah 
            // player melihat ghost, dengan menggunakan
            // function CheckIsPlayerSeeGhost.
            // Hasilnya akan disimpan di variable isPlayerSeeGhost
            bool isPlayerSeeGhost = CheckIsPlayerSeeGhost();
            if (isPlayerSeeGhost == true)
            {
                // Jika player melihat ghost, maka 
                // event OnSeeGhost akan dipanggil
                OnSeeGhost?.Invoke();
                // Kemudian menghapus component script HighlightGhost
                Destroy(this);
            }
        }
    }
}